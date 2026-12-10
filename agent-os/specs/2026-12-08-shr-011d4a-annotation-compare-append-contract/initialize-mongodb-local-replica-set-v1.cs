using MongoDB.Bson;
using MongoDB.Driver;

const string replicaSetName = "d4a-proof-rs0";
const string memberHost = "127.0.0.1:27017";

var client = new MongoClient("mongodb://127.0.0.1:27017/?directConnection=true");
var admin = client.GetDatabase("admin");

try
{
    await admin.RunCommandAsync<BsonDocument>(new BsonDocument("replSetGetStatus", 1));
}
catch (MongoCommandException exception) when (exception.Code is 76 or 94)
{
    var configuration = new BsonDocument
    {
        { "_id", replicaSetName },
        {
            "members",
            new BsonArray
            {
                new BsonDocument
                {
                    { "_id", 0 },
                    { "host", memberHost },
                },
            }
        },
    };

    await admin.RunCommandAsync<BsonDocument>(new BsonDocument("replSetInitiate", configuration));
}

var deadline = DateTime.UtcNow.AddSeconds(30);
while (DateTime.UtcNow < deadline)
{
    try
    {
        var status = await admin.RunCommandAsync<BsonDocument>(new BsonDocument("replSetGetStatus", 1));
        var setName = status.GetValue("set", string.Empty).AsString;
        var member = status["members"].AsBsonArray
            .Select(value => value.AsBsonDocument)
            .Single(document => document["self"].ToBoolean());

        if (setName == replicaSetName && member["stateStr"].AsString == "PRIMARY")
        {
            var transactionClient = new MongoClient($"mongodb://127.0.0.1:27017/?replicaSet={replicaSetName}&directConnection=true");
            var validationDatabaseName = $"d4a_local_service_validation_{Guid.NewGuid():N}";
            var validationDatabase = transactionClient.GetDatabase(validationDatabaseName);
            var first = validationDatabase.GetCollection<BsonDocument>("first");
            var second = validationDatabase.GetCollection<BsonDocument>("second");

            using (var session = await transactionClient.StartSessionAsync())
            {
                session.StartTransaction();
                await first.InsertOneAsync(session, new BsonDocument("value", 1));
                await second.InsertOneAsync(session, new BsonDocument("value", 2));
                await session.CommitTransactionAsync();
            }

            var firstCount = await first.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
            var secondCount = await second.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
            await transactionClient.DropDatabaseAsync(validationDatabaseName);
            if (firstCount != 1 || secondCount != 1)
            {
                throw new InvalidOperationException("Committed transaction did not preserve both writes.");
            }

            Console.WriteLine($"replica_set={setName}");
            Console.WriteLine($"member={member["name"].AsString}");
            Console.WriteLine("state=PRIMARY");
            Console.WriteLine("transaction=committed-two-collections");
            return;
        }
    }
    catch (MongoCommandException)
    {
        // Election is still converging.
    }

    await Task.Delay(250);
}

throw new TimeoutException("MongoDB single-node replica set did not become PRIMARY within 30 seconds.");
