# Benchmarks

Odinson and System.Text.Json do the same work here with the same types, and both print the same results. What is measured
and on which machines is explained in the [README](../README.md#less-work-less-time).

- `count-instructions.sh` counts the instructions of each operation as Native AOT and prints its best time.
- `count-instructions-netwasm.sh` counts them on WebAssembly with NetWasm.
- `measure-size.sh` builds programs with 10 and 30 types and prints their sizes.

## Classes instead of records

The types are positional records, like the example at the top of the README. For those System.Text.Json first collects the
constructor's arguments, which takes time and memory. A plain class with settable properties spares it that, so there
Odinson is 1.99 to 9.2 times faster. `count-instructions.sh -p:Types=Classes` builds the same benchmarks with classes:

| | Apple M1: STJ | Odinson | Faster | Intel i7: STJ | Odinson | Faster |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Read a tiny event | 89 ns | **14.4 ns** | 6.2× | 194 ns | **26 ns** | 7.4× |
| Write it | 32 ns | **13.1 ns** | 2.5× | 62 ns | **22 ns** | 2.8× |
| Read an order with eight lines | 3.7 µs | **1.0 µs** | 3.6× | 7.6 µs | **2.0 µs** | 3.8× |
| Write it | 1.5 µs | **0.73 µs** | 2.1× | 3.1 µs | **1.2 µs** | 2.5× |
| Read a large object, 79 properties in 31 KB | 100 µs | **30 µs** | 3.3× | 206 µs | **59 µs** | 3.5× |
| Write it | 45 µs | **20 µs** | 2.3× | 94 µs | **34 µs** | 2.8× |
| Read a discussion, replies 60 levels deep, 13 KB | 40 µs | **11 µs** | 3.6× | 78 µs | **20 µs** | 4.0× |
| Write it | 11 µs | **4.8 µs** | 2.3× | 22 µs | **8.3 µs** | 2.6× |
| Read 60 objects, each inside the one before | 13 µs | **1.8 µs** | 7.4× | 26 µs | **2.9 µs** | 9.2× |
| Write them | 3.0 µs | **1.0 µs** | 3.0× | 5.6 µs | **1.3 µs** | 4.3× |
| Read a thousand orders | 3.9 ms | **1.2 ms** | 3.2× | 8.0 ms | **2.4 ms** | 3.3× |
| Write them | 1.5 ms | **0.74 ms** | 1.99× | 3.0 ms | **1.2 ms** | 2.5× |

The large object is a class in both tables. Each number is the median of six runs, and of 18 on the M1 for writing one order
and the thousand orders. The runs agree within 20%, except single ones on the M1: one read the tiny event with Odinson in
39 ns, and four others took a quarter to a half longer than the median. The medians hardly depend on them.

The bytes allocated:

| | System.Text.Json | Odinson |
| --- | ---: | ---: |
| Read a tiny event | 24 | 24 |
| Read an order with eight lines | 2,528 | **2,056** |
| Read a large object | 54,600 | **54,056** |
| Read a discussion, replies 60 levels deep | 41,960 | **27,952** |
| Read a thousand orders | 2,073,192 | 2,072,720 |
| Write any of them to a buffer | 0 | 0 |
