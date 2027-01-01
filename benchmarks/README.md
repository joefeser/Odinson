# Benchmarks

Odinson and System.Text.Json do the same work here with the same types, and both print the same results. What is measured
and on which machines is explained in the [README](../README.md#less-work-less-time).

- `count-instructions.sh` counts the instructions of each operation as Native AOT and prints its best time.
- `count-instructions-netwasm.sh` counts them on WebAssembly with NetWasm.
- `measure-size.sh` builds programs with 10 and 30 types and prints their sizes.
- `compare-with-simdjson.sh` reads the `twitter.json` of [simdjson](https://github.com/simdjson/simdjson), a fast JSON parser
  for C++, with both libraries and with simdjson.

## Classes instead of records

The types are positional records, like the example at the top of the README. For those System.Text.Json first collects the
constructor's arguments, which takes time and memory. A plain class with settable properties spares it that, so there
Odinson is 1.99 to 9.1 times faster. `count-instructions.sh -p:Types=Classes` builds the same benchmarks with classes:

| | Apple M1: STJ | Odinson | Faster | Intel i7: STJ | Odinson | Faster |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Read a tiny event | 91 ns | **14.8 ns** | 6.2× | 188 ns | **27 ns** | 7.0× |
| Write it | 32 ns | **13.2 ns** | 2.5× | 62 ns | **23 ns** | 2.7× |
| Read an order with eight lines | 3.7 µs | **1.0 µs** | 3.6× | 7.6 µs | **2.1 µs** | 3.6× |
| Write it | 1.6 µs | **0.76 µs** | 2.1× | 3.1 µs | **1.3 µs** | 2.5× |
| Read a large object, 79 properties in 31 KB | 100 µs | **30 µs** | 3.3× | 200 µs | **60 µs** | 3.3× |
| Write it | 45 µs | **20 µs** | 2.3× | 94 µs | **35 µs** | 2.7× |
| Read a discussion, replies 60 levels deep, 13 KB | 39 µs | **11 µs** | 3.6× | 78 µs | **21 µs** | 3.8× |
| Write it | 11 µs | **4.8 µs** | 2.4× | 22 µs | **8.5 µs** | 2.6× |
| Read 60 objects, each inside the one before | 13 µs | **1.8 µs** | 7.5× | 26 µs | **2.8 µs** | 9.1× |
| Write them | 3.0 µs | **1.0 µs** | 2.9× | 5.5 µs | **1.3 µs** | 4.4× |
| Read a hundred messages in Japanese, 36 KB | 166 µs | **67 µs** | 2.5× | 272 µs | **105 µs** | 2.6× |
| Write them | 42 µs | **13 µs** | 3.2× | 70 µs | **22 µs** | 3.2× |
| Read a thousand orders | 3.9 ms | **1.3 ms** | 3.1× | 7.7 ms | **2.4 ms** | 3.2× |
| Write them | 1.5 ms | **0.75 ms** | 1.99× | 3.0 ms | **1.3 ms** | 2.4× |

The large object and the messages are classes in both tables. Each number is the median of six runs. They agree within 12%,
except single ones of Odinson's on the M1: two took half as long again, for writing the tiny event and for reading the
thousand orders, and one a fifth longer, for writing those. The medians hardly depend on them.

The bytes allocated:

| | System.Text.Json | Odinson |
| --- | ---: | ---: |
| Read a tiny event | 24 | 24 |
| Read an order with eight lines | 2,528 | **2,056** |
| Read a large object | 54,600 | **54,056** |
| Read a discussion, replies 60 levels deep | 41,960 | **27,952** |
| Read a thousand orders | 2,073,192 | 2,072,720 |
| Write any of them to a buffer | 0 | 0 |
