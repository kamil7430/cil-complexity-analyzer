FROM mcr.microsoft.com/dotnet/sdk:10.0 AS worker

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

FROM mcr.microsoft.com/dotnet/runtime:10.0-noble-chiseled AS prepare

WORKDIR /app/

USER root

RUN --mount=type=bind,from=instrumenter,source=/build/,target=/tmp/instrumenter/ \
    ["dotnet", "/tmp/instrumenter/CilInjection.Cli.dll", "/usr/share/dotnet/shared/Microsoft.NETCore.App/", "--recursive"]

COPY ./libs/asd/Graphs.dll ./
RUN --mount=type=bind,from=instrumenter,source=/build/,target=/tmp/instrumenter/ \
    ["dotnet", "/tmp/instrumenter/CilInjection.Cli.dll", "./Graphs.dll"]

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-noble-chiseled AS final

ENV DOTNET_NOLOGO=true
ENV DOTNET_CLI_TELEMETRY_OPTOUT=true

WORKDIR /usr/share/dotnet/

COPY --from=prepare /usr/share/dotnet/ ./

WORKDIR /app/results/

WORKDIR /app/

COPY --from=prepare /app/ ./
COPY --from=worker /build/ ./

ENTRYPOINT ["/usr/share/dotnet/dotnet", "CilComplexityAnalyzer.ContainerWorker.dll"]