# Build args
ARG DOTNET_VERSION=9.0

# ---------- Builder stage ----------
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION}-noble AS builder
ENV DOTNET_CLI_TELEMETRY_OPTIN=1
ENV DOTNET_NOLOGO=1
WORKDIR /src


# NuGet cache volume (mounted at build time)
RUN dotnet nuget locals all clear 2>/dev/null || true

COPY *.sln ./
COPY Directory.Build.props ./

# Copy csproj files first for layer caching
COPY app/WpfClient/*.csproj ./app/WpfClient/
COPY tests/WpfClient.Automation.Tests/*.csproj ./tests/WpfClient.Automation.Tests/

# Restore
RUN dotnet restore

# Copy full source tree
COPY . .

# Build (Release config)
RUN dotnet build -c Release --no-restore

# ---------- Test stage (unit tests only — no UI needed) ----------
FROM builder AS tester
RUN dotnet test -c Release --no-build \
    --filter "Category!=Integration&Category!=Automation" \
    --logger "console;verbosity=normal"

# ---------- Packager (publish self-contained) ----------
FROM builder AS packager
ARG BUILD_CONFIG=Release
ARG TARGET_RID=win-x64
ENV BUILD_CONFIG=${BUILD_CONFIG}

# Publish as a single file for target RID. Default is win-x64 (WPF requires Windows runtime).
# Override with: docker build --target packager --build-arg TARGET_RID=linux-x64 .
RUN dotnet publish app/WpfClient/WpfClient.csproj \
    -c ${BUILD_CONFIG} \
    -o /out \
    -r ${TARGET_RID} \
    --self-contained \
    -p:PublishSingleFile=true

# ---------- Final (minimal scratch) ----------
FROM scratch
COPY --from=packager /out /
