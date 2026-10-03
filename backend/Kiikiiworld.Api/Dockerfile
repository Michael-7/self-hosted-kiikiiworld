FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Kiikiiworld.Api.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
# yt-dlp for the admin downloads page: ffmpeg merges video+audio and converts to mp3,
# deno is the JS runtime yt-dlp needs for YouTube. Standalone yt-dlp binary, so no python.
ARG TARGETARCH
RUN apt-get update \
    && apt-get install -y --no-install-recommends ffmpeg curl unzip ca-certificates \
    && rm -rf /var/lib/apt/lists/* \
    && case "$TARGETARCH" in \
         arm64) YTDLP=yt-dlp_linux_aarch64; DENO=deno-aarch64-unknown-linux-gnu.zip ;; \
         *)     YTDLP=yt-dlp_linux;         DENO=deno-x86_64-unknown-linux-gnu.zip ;; \
       esac \
    && curl -fsSL -o /usr/local/bin/yt-dlp "https://github.com/yt-dlp/yt-dlp/releases/latest/download/$YTDLP" \
    && chmod +x /usr/local/bin/yt-dlp \
    && curl -fsSL -o /tmp/deno.zip "https://github.com/denoland/deno/releases/latest/download/$DENO" \
    && unzip /tmp/deno.zip -d /usr/local/bin \
    && rm /tmp/deno.zip

WORKDIR /app
COPY --from=build /app .
ENV DataDir=/data
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Kiikiiworld.Api.dll"]
