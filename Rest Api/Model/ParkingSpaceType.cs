using System.Text.Json.Serialization;

namespace Rest_Api.Model;

[JsonConverter(typeof(JsonStringEnumConverter<ParkingSpaceType>))]
public enum ParkingSpaceType
{
    [JsonStringEnumMemberName("normal")]
    Normal,

    [JsonStringEnumMemberName("el")]
    El,

    [JsonStringEnumMemberName("handicappet")]
    Handicappet
}
