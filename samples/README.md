# Samples

Small projects that run as they are. Each uses the published package, so you can copy its
folder and go on from there.

| Project | What it shows | How to run it |
| --- | --- | --- |
| [FirstSteps](FirstSteps) | Reading, changing and writing objects, and what an error says | `dotnet run` |
| [Streaming](Streaming) | A million JSON lines to a file and back, one at a time | `dotnet run -c Release` |
| [WebApi](WebApi) | An ASP.NET Core server that reads and writes the bodies with Odinson | `dotnet run`, then `curl localhost:5080/orders` |
| [WebApiBodies](WebApiBodies) | The same, with handlers that take and return your types | `dotnet run`, then send it an order |
| [Mvc](Mvc) | Controllers that take and return your types | `dotnet run`, then send it an order |
| [HttpClient](HttpClient) | A client for that server, which must be running | `dotnet run` |
| [NativeAot](NativeAot) | A native program | `dotnet publish -c Release`, then start the program in the `publish` folder |
| [WebAssembly](WebAssembly) | The same for WebAssembly, with [NetWasm](https://github.com/zion-sati/NetWasm) | `dotnet run -c Release` |

[How to do each thing](../docs/usage.md) explains the calls that they use.

`check.sh` builds and runs all but the last one and compares what they print with their
`output.txt`. The tests of this repository run it with the package that they just built.
