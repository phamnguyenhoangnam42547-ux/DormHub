FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY DormHub.sln ./
COPY src/DormHub.Domain/DormHub.Domain.csproj src/DormHub.Domain/
COPY src/DormHub.Application/DormHub.Application.csproj src/DormHub.Application/
COPY src/DormHub.Infrastructure/DormHub.Infrastructure.csproj src/DormHub.Infrastructure/
COPY src/DormHub.Api/DormHub.Api.csproj src/DormHub.Api/
COPY tests/DormHub.Tests/DormHub.Tests.csproj tests/DormHub.Tests/
RUN dotnet restore
COPY . .
RUN dotnet publish src/DormHub.Api/DormHub.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "DormHub.Api.dll"]
