// The C++ side of compare-with-simdjson.sh: the same members into the same objects, with both of simdjson's ways to read.
#include "simdjson.h"
#include <algorithm>
#include <chrono>
#include <cstdio>
#include <cstring>

using namespace simdjson;

struct User {
  uint64_t id;
  std::string name, screen_name, location, description;
  bool verified;
  uint64_t followers_count, friends_count, statuses_count;
};

struct Tweet {
  std::string created_at;
  uint64_t id;
  std::string text;
  User user;
  uint64_t retweet_count, favorite_count;
};

using Tweets = std::vector<Tweet>;

static std::string text(ondemand::value value) { return std::string(std::string_view(value.get_string())); }
static std::string text(dom::element value) { return std::string(std::string_view(value)); }

// The members in the order in which they are in the file, which is the fastest for both.
template <class Object> static Tweet read_tweet(Object &tweet) {
  Tweet result;
  result.created_at = text(tweet["created_at"]);
  result.id = uint64_t(tweet["id"]);
  result.text = text(tweet["text"]);
  Object user = tweet["user"];
  result.user.id = uint64_t(user["id"]);
  result.user.name = text(user["name"]);
  result.user.screen_name = text(user["screen_name"]);
  result.user.location = text(user["location"]);
  result.user.description = text(user["description"]);
  result.user.followers_count = uint64_t(user["followers_count"]);
  result.user.friends_count = uint64_t(user["friends_count"]);
  result.user.verified = bool(user["verified"]);
  result.user.statuses_count = uint64_t(user["statuses_count"]);
  result.retweet_count = uint64_t(tweet["retweet_count"]);
  result.favorite_count = uint64_t(tweet["favorite_count"]);
  return result;
}

static Tweets read_on_demand(ondemand::parser &parser, const padded_string &json) {
  Tweets result;
  ondemand::document document = parser.iterate(json);
  for (ondemand::object tweet : document["statuses"]) result.push_back(read_tweet(tweet));
  return result;
}

static Tweets read_checked(dom::parser &parser, const padded_string &json) {
  Tweets result;
  dom::element document = parser.parse(json);
  for (dom::object tweet : dom::array(document["statuses"])) result.push_back(read_tweet(tweet));
  return result;
}

static uint64_t sum(const Tweets &tweets) {
  uint64_t sum = 0;
  for (const Tweet &tweet : tweets) {
    const User &user = tweet.user;
    sum += tweet.id + tweet.retweet_count + tweet.favorite_count + tweet.created_at.size() + tweet.text.size();
    sum += user.id + user.followers_count + user.friends_count + user.statuses_count + user.verified;
    sum += user.name.size() + user.screen_name.size() + user.location.size() + user.description.size();
  }
  return sum;
}

template <class Read> static void measure(const char *name, Read read) {
  constexpr int rounds = 60, reads_per_round = 20;
  volatile size_t used = 0;
  for (int i = 0; i < rounds * reads_per_round; i++) used = used + read().size();
  double best = 1e99;
  for (int round = 0; round < rounds; round++) {
    auto start = std::chrono::steady_clock::now();
    for (int i = 0; i < reads_per_round; i++) used = used + read().size();
    std::chrono::duration<double, std::micro> time = std::chrono::steady_clock::now() - start;
    best = std::min(best, time.count() / reads_per_round);
  }
  printf("%s %.1f us, sum %llu\n", name, best, static_cast<unsigned long long>(sum(read())));
}

int main(int count, char **arguments) {
  if (count != 3) {
    fprintf(stderr, "Usage: simdjson <checked or on-demand> <file>\n");
    return 1;
  }
  padded_string json = padded_string::load(arguments[2]);
  if (!strcmp(arguments[1], "checked")) {
    dom::parser parser;
    measure("simdjson", [&] { return read_checked(parser, json); });
  } else {
    ondemand::parser parser;
    measure("simdjson-on-demand", [&] { return read_on_demand(parser, json); });
  }
}
