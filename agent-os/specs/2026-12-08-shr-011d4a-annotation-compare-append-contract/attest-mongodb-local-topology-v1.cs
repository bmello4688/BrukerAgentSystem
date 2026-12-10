using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Driver;

const string contract = "d4a-mongodb-topology-attestation-v1";
const string replicaSetName = "d4a-proof-rs0";
const string memberHost = "127.0.0.1:27017";
const string storageEngineName = "wiredTiger";
const string bindIp = "127.0.0.1";
const int port = 27017;

var client = new MongoClient("mongodb://127.0.0.1:27017/?directConnection=true&serverSelectionTimeoutMS=5000");
var admin = client.GetDatabase("admin");

var status = await admin.RunCommandAsync<BsonDocument>(new BsonDocument("replSetGetStatus", 1));
var configurationResult = await admin.RunCommandAsync<BsonDocument>(new BsonDocument("replSetGetConfig", 1));
var serverStatus = await admin.RunCommandAsync<BsonDocument>(new BsonDocument("serverStatus", 1));
var commandLine = await admin.RunCommandAsync<BsonDocument>(new BsonDocument("getCmdLineOpts", 1));

var statusMembers = status["members"].AsBsonArray.Select(value => value.AsBsonDocument).ToArray();
var configuredMembers = configurationResult["config"].AsBsonDocument["members"].AsBsonArray
    .Select(value => value.AsBsonDocument)
    .ToArray();
var parsedOptions = commandLine["parsed"].AsBsonDocument;

if (status.GetValue("set", string.Empty).AsString != replicaSetName ||
    statusMembers.Length != 1 ||
    configuredMembers.Length != 1 ||
    configurationResult["config"].AsBsonDocument["_id"].AsString != replicaSetName ||
    configuredMembers[0]["_id"].ToInt32() != 0 ||
    configuredMembers[0]["host"].AsString != memberHost ||
    statusMembers[0]["_id"].ToInt32() != 0 ||
    statusMembers[0]["name"].AsString != memberHost ||
    !statusMembers[0].GetValue("self", false).ToBoolean() ||
    statusMembers[0]["state"].ToInt32() != 1 ||
    statusMembers[0]["stateStr"].AsString != "PRIMARY" ||
    serverStatus["storageEngine"].AsBsonDocument["name"].AsString != storageEngineName ||
    parsedOptions["storage"].AsBsonDocument["engine"].AsString != storageEngineName ||
    parsedOptions["replication"].AsBsonDocument["replSetName"].AsString != replicaSetName ||
    parsedOptions["net"].AsBsonDocument["bindIp"].AsString != bindIp ||
    parsedOptions["net"].AsBsonDocument["port"].ToInt32() != port)
{
    throw new InvalidOperationException("Live MongoDB topology does not match the reviewed local single-node authority.");
}

string canonical = string.Join('\n',
[
    contract,
    $"replica_set={replicaSetName}",
    "configured_member_count=1",
    "configured_member_id=0",
    $"configured_member_host={memberHost}",
    "status_member_count=1",
    "status_member_id=0",
    $"status_member_name={memberHost}",
    "status_member_self=true",
    "status_member_state=1",
    "status_member_state_text=PRIMARY",
    $"storage_engine={storageEngineName}",
    $"effective_replica_set={replicaSetName}",
    $"effective_bind_ip={bindIp}",
    $"effective_port={port}",
    string.Empty,
]);
string topologySha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();

Console.WriteLine(JsonSerializer.Serialize(new
{
    contract,
    replica_set = replicaSetName,
    configured_member_count = 1,
    configured_member_id = 0,
    configured_member_host = memberHost,
    status_member_count = 1,
    status_member_id = 0,
    status_member_name = memberHost,
    status_member_self = true,
    status_member_state = 1,
    status_member_state_text = "PRIMARY",
    storage_engine = storageEngineName,
    effective_replica_set = replicaSetName,
    effective_bind_ip = bindIp,
    effective_port = port,
    topology_sha256 = topologySha256,
}));
