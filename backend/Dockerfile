FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the package cache layer survives source-only changes.
COPY ImageSearch.Api/ImageSearch.Api.csproj ImageSearch.Api/
RUN dotnet restore ImageSearch.Api/ImageSearch.Api.csproj

COPY ImageSearch.Api/ ImageSearch.Api/
RUN dotnet publish ImageSearch.Api/ImageSearch.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# SkiaSharp's Linux native library links against fontconfig.
RUN apt-get update \
    && apt-get install -y --no-install-recommends libfontconfig1 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

# Processed images land in {ContentRoot}/storage (Storage:RootPath); the
# non-root app user needs to own it to write there.
RUN mkdir -p /app/storage && chown -R $APP_UID /app/storage
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "ImageSearch.Api.dll"]
