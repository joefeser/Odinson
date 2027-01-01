using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Odinson.Benchmarks;

namespace Odinson.SimdjsonBenchmarks;

// Reads the file over and over, and prints the best time of several rounds and a sum of all that was read.
internal static class Program
{
    private const int Rounds = 60;
    private const int ReadsPerRound = 20;

    public static int Main(string[] args)
    {
        if (args is not [var library, var path])
        {
            Console.Error.WriteLine("Usage: Odinson.SimdjsonBenchmarks <Odinson or SystemTextJson> <file>");
            return 1;
        }

        byte[] json = File.ReadAllBytes(path);
        Func<Tweets> read = library == "Odinson"
            ? () => Tweets.FromJson(json)!
            : () => JsonSerializer.Deserialize(json, TweetsContext.Default.Tweets)!;

        WarmUp.Run(() => read());
        TimeSpan best = TimeSpan.MaxValue;
        for (int round = 0; round < Rounds; round++)
        {
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < ReadsPerRound; i++)
                read();
            TimeSpan time = Stopwatch.GetElapsedTime(start);
            best = time < best ? time : best;
        }

        Console.WriteLine($"{library} {best.TotalMicroseconds / ReadsPerRound:F1} us, sum {Sum(read())}");
        return 0;
    }

    private static ulong Sum(Tweets tweets)
    {
        ulong sum = 0;
        foreach (Tweet tweet in tweets.Statuses)
        {
            User user = tweet.User;
            sum += tweet.Id + tweet.RetweetCount + tweet.FavoriteCount + Length(tweet.CreatedAt) + Length(tweet.Text);
            sum += user.Id + user.FollowersCount + user.FriendsCount + user.StatusesCount + (user.Verified ? 1UL : 0);
            sum += Length(user.Name) + Length(user.ScreenName) + Length(user.Location) + Length(user.Description);
        }

        return sum;
    }

    // As UTF-8, which the C++ program has.
    private static ulong Length(string text) => (ulong)Encoding.UTF8.GetByteCount(text);
}
