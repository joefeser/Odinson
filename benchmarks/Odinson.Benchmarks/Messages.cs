using System.Text;
using System.Text.Json.Serialization;

namespace Odinson.Benchmarks;

// What a program keeps of a service's answer. The service sends more, and what this type doesn't have is passed over.
[Json]
public partial class MessagePage
{
    public List<Message> Messages { get; set; } = [];
}

[Json]
public partial class Message
{
    public long Id { get; set; }

    public string Author { get; set; } = "";

    public string Text { get; set; } = "";

    public DateTimeOffset At { get; set; }

    public long? AnswerTo { get; set; }
}

[JsonSerializable(typeof(MessagePage))]
internal sealed partial class MessageContext : JsonSerializerContext;

// A hundred messages in Japanese with 18-digit numbers, as a service sends them: the text in UTF-8 without escapes, with line
// breaks and indentation.
internal static class SampleMessages
{
    private const int Count = 100;
    private const long FirstId = 505_874_924_095_815_681;

    private static readonly string[] s_texts =
    [
        "おはようございます。今日はとても天気がいいので、午後から公園まで散歩に行くつもりです。",
        "新しいバージョンを公開しました！詳しい説明はこちらをご覧ください。 https://example.com/news/12",
        "電車が二十分ほど遅れています。\\n会議には間に合わないかもしれません、先に始めてください。",
        "昨日の夕食はカレーでした 🍛 とてもおいしかったので、また来週も作ります。",
    ];

    public static byte[] Create()
    {
        var json = new StringBuilder("{\n  \"Messages\": [");
        for (int i = 0; i < Count; i++)
            json.Append(i == 0 ? "\n" : ",\n").Append(CreateMessage(i));
        return Encoding.UTF8.GetBytes(json.Append("\n  ]\n}\n").ToString());
    }

    private static string CreateMessage(int i) => $$"""
            {
              "Id": {{FirstId + i * 7_919L}},
              "Kind": "message",
              "Author": "利用者{{i % 17}}",
              "AuthorDetails": {
                "Name": "利用者{{i % 17}}番",
                "Place": "東京都",
                "About": "写真と音楽と\"猫\"が好きです。よろしくお願いします。",
                "Followers": {{i * 31}},
                "Verified": false,
                "Links": [
                  {
                    "Address": "https://example.com/people/{{i % 17}}",
                    "Places": [
                      0,
                      22
                    ]
                  }
                ]
              },
              "Text": "{{s_texts[i % s_texts.Length]}}",
              "At": "2026-12-31T10:{{i % 60:00}}:00+09:00",
              "AnswerTo": {{(i % 3 == 0 ? FirstId - i * 104_729L : "null")}},
              "Mentions": [],
              "Language": "ja",
              "Seen": {{i * 1009}}
            }
        """;
}
