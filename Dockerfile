# Build args
ARG DOTNET_VERSION=9.0
# Pin the base image by digest. BuildKit otherwise re-resolves the mutable tag
# "9.0-noble" against MCR on every build (a HEAD to /v2/.../manifests/9.0-noble),
# and that request is intermittently reset (EOF) on this network. The digest below
# is already in the local buildx content cache, so FROM resolves fully offline.
ARG DOTNET_SDK_DIGEST=sha256:eeaa543fc683baaae7389e83786f749add545f68cd2fecff19212f23a3bec58f

# ---------- Builder stage ----------
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION}-noble@${DOTNET_SDK_DIGEST} AS builder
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

# ---------- Final (minimal scratch — artifact extraction) ----------
# This stage's filesystem is exactly the publish output (no Linux system files,
# no symlinks). Export THIS stage to the host, not "packager":
#   docker build --target publish -o ./publish-win .
# Exporting "packager" would try to copy the whole Ubuntu SDK rootfs to Windows
# and fail on the /bin -> usr/bin symlink (needs SeCreateSymbolicLinkPrivilege).
FROM scratch AS publish
COPY --from=packager /out /
