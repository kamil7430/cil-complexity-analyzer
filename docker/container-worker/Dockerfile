# Stage 1: Build the worker application
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# Copy shared contract project first (changes infrequently, helps caching)
WORKDIR /src/CilComplexityAnalyzer.Contract/
COPY ./src/CilComplexityAnalyzer.Contract/ ./

# Copy only the worker .csproj to cache NuGet restore layer
WORKDIR /src/CilComplexityAnalyzer.ContainerWorker/
COPY ./src/CilComplexityAnalyzer.ContainerWorker/CilComplexityAnalyzer.ContainerWorker.csproj ./

# Restore NuGet dependencies
WORKDIR /src/
RUN dotnet restore ./CilComplexityAnalyzer.ContainerWorker/CilComplexityAnalyzer.ContainerWorker.csproj

# Copy the remaining worker source code and publish without a native apphost
COPY ./src/CilComplexityAnalyzer.ContainerWorker ./CilComplexityAnalyzer.ContainerWorker
RUN dotnet publish ./CilComplexityAnalyzer.ContainerWorker/CilComplexityAnalyzer.ContainerWorker.csproj \
    -c Release \
    -o /build/ \
    /p:UseAppHost=false

# Stage 2: Build the instrumenter CLI and patch the .NET runtime & external libraries
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS instrument

# Copy core instrumentation libraries
WORKDIR /src/CilInjection.Core/
COPY ./src/CilInjection.Core/ ./

WORKDIR /src/InstructionCounterCoreLib/
COPY ./src/InstructionCounterCoreLib/ ./

# Copy only the CLI .csproj to cache NuGet restore layer
WORKDIR /src/CilInjection.Cli/
COPY ./src/CilInjection.Cli/CilInjection.Cli.csproj ./

# Restore NuGet dependencies for the CLI tool
WORKDIR /src/
RUN dotnet restore ./CilInjection.Cli/CilInjection.Cli.csproj

# Copy CLI source code and publish without a native apphost
COPY ./src/CilInjection.Cli/ ./CilInjection.Cli
RUN dotnet publish ./CilInjection.Cli/CilInjection.Cli.csproj \
    -c Release \
    -o /build/ \
    /p:UseAppHost=false

# Ensure root permissions to modify files inside /usr/share/dotnet
USER root

# Recursively patch the shared .NET runtime assemblies in place
RUN dotnet /build/CilInjection.Cli.dll /usr/share/dotnet/shared/Microsoft.NETCore.App/ --recursive

# Copy and patch the external target library
COPY ./libs/asd/Graphs.dll /
RUN dotnet /build/CilInjection.Cli.dll /Graphs.dll

# Stage 3: Final minimal image
# Uses runtime-deps (no built-in .NET) to avoid duplicating the unpatched runtime in image layers
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-noble-chiseled AS final

# Disable .NET welcome banner and telemetry
ENV DOTNET_NOLOGO=true
ENV DOTNET_CLI_TELEMETRY_OPTOUT=true

# Copy only the required runtime host and patched Microsoft.NETCore.App assemblies
# (intentionally skips sdk/, packs/, and shared/Microsoft.AspNetCore.App/ to keep the image small)
WORKDIR /usr/share/dotnet/
COPY --from=instrument /usr/share/dotnet/dotnet ./
COPY --from=instrument /usr/share/dotnet/LICENSE.txt ./
COPY --from=instrument /usr/share/dotnet/ThirdPartyNotices.txt ./
COPY --from=instrument /usr/share/dotnet/host ./host
COPY --from=instrument /usr/share/dotnet/shared/Microsoft.NETCore.App/ ./shared/Microsoft.NETCore.App/

# Pre-create the results directory (for output files)
WORKDIR /app/results/

# Copy published worker binaries and the patched external library
WORKDIR /app/
COPY --from=build /build/ ./
COPY --from=instrument /Graphs.dll ./

# Run the worker using the patched .NET host
ENTRYPOINT ["/usr/share/dotnet/dotnet", "CilComplexityAnalyzer.ContainerWorker.dll"]