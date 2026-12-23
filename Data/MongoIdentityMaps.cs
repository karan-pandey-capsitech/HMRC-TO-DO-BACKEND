using Microsoft.AspNetCore.Identity;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Data;

public static class MongoIdentityMaps
{
    public static void Register()
    {
        if (!BsonClassMap.IsClassMapRegistered(typeof(IdentityUser<string>)))
        {
            BsonClassMap.RegisterClassMap<IdentityUser<string>>(map =>
            {
                map.AutoMap();
                map.MapIdMember(user => user.Id)
                    .SetSerializer(new StringSerializer(BsonType.ObjectId));
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(IdentityUser)))
        {
            BsonClassMap.RegisterClassMap<IdentityUser>(map => map.AutoMap());
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(AppUser)))
        {
            BsonClassMap.RegisterClassMap<AppUser>(map => map.AutoMap());
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(IdentityRole<string>)))
        {
            BsonClassMap.RegisterClassMap<IdentityRole<string>>(map =>
            {
                map.AutoMap();
                map.MapIdMember(role => role.Id)
                    .SetSerializer(new StringSerializer(BsonType.ObjectId));
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(IdentityRole)))
        {
            BsonClassMap.RegisterClassMap<IdentityRole>(map => map.AutoMap());
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(AppRole)))
        {
            BsonClassMap.RegisterClassMap<AppRole>(map => map.AutoMap());
        }
    }
}
