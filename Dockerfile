# syntax=docker/dockerfile:1

# Both build stages run on the machine's own architecture and cross-compile, so a multi-platform build needs no
# emulation.
FROM --platform=$BUILDPLATFORM node:22-alpine AS web
WORKDIR /web
COPY src/web/package.json src/web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY src/web/ ./
RUN npm run build

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS api
ARG TARGETARCH
WORKDIR /source
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Ragtime.Api/Ragtime.Api.csproj src/Ragtime.Api/
COPY src/Ragtime.ServiceDefaults/Ragtime.ServiceDefaults.csproj src/Ragtime.ServiceDefaults/
RUN dotnet restore src/Ragtime.Api -a $TARGETARCH
COPY src/Ragtime.Api/ src/Ragtime.Api/
COPY src/Ragtime.ServiceDefaults/ src/Ragtime.ServiceDefaults/
RUN dotnet publish src/Ragtime.Api -a $TARGETARCH --no-restore -c Release -o /app
# The samples folder may be empty or missing, which COPY cannot express.
RUN --mount=type=bind,target=/context \
    mkdir -p /app/samples && if [ -d /context/samples ]; then cp -R /context/samples/. /app/samples/; fi

# "extra" adds ICU and time zone data, which SqlClient needs. Chiseled images have no shell or package manager.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /web/dist ./wwwroot
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Ragtime.Api.dll"]
