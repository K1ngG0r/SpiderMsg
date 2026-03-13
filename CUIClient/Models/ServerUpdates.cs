// using System.Text.Json.Serialization;

// namespace SpiderMSG.Models;
// private sealed record ServerUpdate(
//     [property: JsonPropertyName("Id")] string Id,
//     [property: JsonPropertyName("Sender")] ServerUpdateSender Sender,
//     [property: JsonPropertyName("Content")] string Content,
//     [property: JsonPropertyName("ChatId")] string ChatId,
//     [property: JsonPropertyName("Timestamp")] long? Timestamp = null
// );

// private sealed record ServerUpdateSender(
//     [property: JsonPropertyName("UserName")] string UserName,
//     [property: JsonPropertyName("ProfilePicture")] string? ProfilePicture,
//     [property: JsonPropertyName("Description")] string? Description,
//     [property: JsonPropertyName("PublicKey")] string? PublicKey
// );