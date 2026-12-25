FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG TARGETARCH
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/SpeedtestWatcher.Application/SpeedtestWatcher.Application.csproj src/SpeedtestWatcher.Application/
COPY src/SpeedtestWatcher.Web/SpeedtestWatcher.Web.csproj src/SpeedtestWatcher.Web/

RUN dotnet restore src/SpeedtestWatcher.Web/SpeedtestWatcher.Web.csproj -a $TARGETARCH

COPY . .
WORKDIR /src/src/SpeedtestWatcher.Web
ARG VERSION
RUN dotnet publish -c Release -a $TARGETARCH --no-restore -o /app/publish /p:UseAppHost=false ${VERSION:+/p:Version=$VERSION}

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
    curl \
    ca-certificates \
    fontconfig \
    libfontconfig1 \
    iperf3 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

RUN mkdir -p /app/data /app/bin && chown -R ${APP_UID}:${APP_UID} /app/data /app/bin

ARG PORT=2003
ENV PORT=${PORT}
ENV DOTNET_RUNNING_IN_CONTAINER=true

USER ${APP_UID}

VOLUME ["/app/data", "/app/bin"]
EXPOSE ${PORT}

HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 CMD curl -fsS "http://127.0.0.1:${PORT}/healthz" || exit 1

ENTRYPOINT ["dotnet", "SpeedtestWatcher.Web.dll"]
