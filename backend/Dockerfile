FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY PetFeeder.Api/PetFeeder.Api.csproj PetFeeder.Api/
RUN dotnet restore PetFeeder.Api
COPY . .
RUN dotnet publish PetFeeder.Api --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir /data && chown $APP_UID /data
USER $APP_UID
ENTRYPOINT ["dotnet", "PetFeeder.Api.dll"]
