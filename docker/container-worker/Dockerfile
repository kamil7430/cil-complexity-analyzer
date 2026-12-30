FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src/CilComplexityAnalyzer.Contract/
COPY ./src/CilComplexityAnalyzer.Contract/ ./

WORKDIR /src/CilComplexityAnalyzer.ContainerWorker/
COPY ./src/CilComplexityAnalyzer.ContainerWorker/CilComplexityAnalyzer.ContainerWorker.csproj ./

WORKDIR /src/
RUN dotnet restore ./CilComplexityAnalyzer.ContainerWorker/CilComplexityAnalyzer.ContainerWorker.csproj

COPY ./src/CilComplexityAnalyzer.ContainerWorker ./CilComplexityAnalyzer.ContainerWorker
RUN dotnet publish ./CilComplexityAnalyzer.ContainerWorker/CilComplexityAnalyzer.ContainerWorker.csproj \
    -c Release \
    -o /build/ \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS instrumenter

WORKDIR /src/CilInjection.Core/
COPY ./src/CilInjection.Core/ ./

WORKDIR /src/InstructionCounterCoreLib/
COPY ./src/InstructionCounterCoreLib/ ./

WORKDIR /src/CilInjection.Cli/
COPY ./src/CilInjection.Cli/CilInjection.Cli.csproj ./

WORKDIR /src/
RUN dotnet restore ./CilInjection.Cli/CilInjection.Cli.csproj

COPY ./src/CilInjection.Cli/ ./CilInjection.Cli
RUN dotnet publish ./CilInjection.Cli/CilInjection.Cli.csproj \
    -c Release \
    -o /build/ \
    /p:UseAppHost=false

FROM rust:1-slim AS jail

WORKDIR /src/MiniJail/
COPY ./src/MiniJail/Cargo.toml ./src/MiniJail/Cargo.lock ./src/MiniJail/rust-toolchain.toml ./
COPY ./src/MiniJail/.cargo/ ./.cargo/
COPY ./src/MiniJail/src/ ./src/
RUN target="$(uname -m)-unknown-linux-musl" \
    && cargo build --release --locked --target "$target" \
    && cp "target/$target/release/minijail" /minijail

FROM mcr.microsoft.com/dotnet/runtime:10.0-noble-chiseled AS final

WORKDIR /app/results/

WORKDIR /app/

USER root

ENV DOTNET_NOLOGO=true
ENV DOTNET_CLI_TELEMETRY_OPTOUT=true

RUN --mount=type=bind,from=instrumenter,source=/build/,target=/tmp/instrumenter/ \
    ["dotnet", "/tmp/instrumenter/CilInjection.Cli.dll", "/usr/share/dotnet/shared/Microsoft.NETCore.App/", "--recursive"]

COPY ./libs/asd/Graphs.dll ./
RUN --mount=type=bind,from=instrumenter,source=/build/,target=/tmp/instrumenter/ \
    ["dotnet", "/tmp/instrumenter/CilInjection.Cli.dll", "./Graphs.dll"]

COPY --from=build /build/ ./
COPY --from=jail /minijail /usr/local/bin/minijail

USER app

ENTRYPOINT ["minijail", "--cpu", "3600", "--wall", "3600000", "--mem", "1024", "--results", "/app/results", \
    "--", "/app/CilComplexityAnalyzer.ContainerWorker.dll"]