FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /tests

COPY ./tests/MiniJail.Tests/ ./

RUN ./build.sh

FROM rust:1-slim AS jail

WORKDIR /src/MiniJail/

COPY ./src/MiniJail/Cargo.toml ./src/MiniJail/Cargo.lock ./src/MiniJail/rust-toolchain.toml ./
COPY ./src/MiniJail/.cargo/ ./.cargo/
COPY ./src/MiniJail/src/ ./src/

RUN target="$(uname -m)-unknown-linux-musl" \
    && cargo build --release --locked --target "$target" \
    && cp "target/$target/release/minijail" /minijail

FROM mcr.microsoft.com/dotnet/runtime:10.0-noble AS final

COPY --from=build /tests/ /tests/
COPY --from=jail /minijail /

ENTRYPOINT ["tests/run.sh", "/minijail"]
