using MongoDB.Bson;
using MongoDB.Driver;

const string replicaSetName = "d4a-proof-rs0";
const string memberHost = "127.0.0.1:27017";
const string storageEngineName = "wiredTiger";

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
        var statusMembers = status["members"].AsBsonArray
            .Select(value => value.AsBsonDocument)
            .ToArray();
        var member = statusMembers.Single(document => document.GetValue("self", false).ToBoolean());

        if (setName == replicaSetName && statusMembers.Length == 1 && member["stateStr"].AsString == "PRIMARY")
        {
            var configurationResult = await admin.RunCommandAsync<BsonDocument>(new BsonDocument("replSetGetConfig", 1));
            var effectiveConfiguration = configurationResult["config"].AsBsonDocument;
            var configuredMembers = effectiveConfiguration["members"].AsBsonArray
                .Select(value => value.AsBsonDocument)
                .ToArray();
            var serverStatus = await admin.RunCommandAsync<BsonDocument>(new BsonDocument("serverStatus", 1));
            var commandLine = await admin.RunCommandAsync<BsonDocument>(new BsonDocument("getCmdLineOpts", 1));
            var parsedOptions = commandLine["parsed"].AsBsonDocument;

            if (effectiveConfiguration["_id"].AsString != replicaSetName ||
                configuredMembers.Length != 1 ||
                configuredMembers[0]["_id"].ToInt32() != 0 ||
                configuredMembers[0]["host"].AsString != memberHost ||
                member["_id"].ToInt32() != 0 ||
                member["name"].AsString != memberHost ||
                member["state"].ToInt32() != 1 ||
                !member.GetValue("self", false).ToBoolean())
            {
                throw new InvalidOperationException("MongoDB replica-set topology does not match the reviewed single-node configuration.");
            }

            if (serverStatus["storageEngine"].AsBsonDocument["name"].AsString != storageEngineName ||
                parsedOptions["storage"].AsBsonDocument["engine"].AsString != storageEngineName ||
                parsedOptions["replication"].AsBsonDocument["replSetName"].AsString != replicaSetName ||
                parsedOptions["net"].AsBsonDocument["bindIp"].AsString != "127.0.0.1" ||
                parsedOptions["net"].AsBsonDocument["port"].ToInt32() != 27017)
            {
                throw new InvalidOperationException("MongoDB effective command-line options do not match the reviewed storage/topology configuration.");
            }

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
            Console.WriteLine($"member_count={statusMembers.Length}");
            Console.WriteLine($"member_id={member["_id"].ToInt32()}");
            Console.WriteLine("state=PRIMARY");
            Console.WriteLine($"storage_engine={storageEngineName}");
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
