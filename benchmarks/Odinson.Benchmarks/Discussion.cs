using System.Text.Json.Serialization;

namespace Odinson.Benchmarks;

// A comment in a discussion. Its replies have replies.
[Json]
public partial record Comment(int Id, string Author, string Text, DateTimeOffset At, int Likes, List<Comment> Replies);

[JsonSerializable(typeof(Comment))]
internal sealed partial class DiscussionContext : JsonSerializerContext;

// A discussion 30 comments deep. Every comment but the last has two short replies and one that goes on. In JSON that is 60
// levels of objects and arrays, four less than both libraries allow.
internal static class SampleDiscussion
{
    private const int Depth = 30;
    private const int ShortReplies = 2;

    public static Comment Create()
    {
        int id = 0;
        return CreateComment(Depth);

        Comment CreateComment(int depth)
        {
            var comment = new Comment(++id, $"user{id % 17}", "I agree with most of this, but not with the second part.",
                new DateTimeOffset(2026, 12, 31, 10, id % 60, 0, TimeSpan.Zero), id % 9, []);
            if (depth > 1)
            {
                for (int i = 0; i < ShortReplies; i++)
                    comment.Replies.Add(CreateComment(1));
                comment.Replies.Add(CreateComment(depth - 1));
            }

            return comment;
        }
    }
}
