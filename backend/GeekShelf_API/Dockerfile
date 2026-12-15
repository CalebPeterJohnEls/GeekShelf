FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["backend/GeekShelf_API/GeekShelf_API.csproj", "backend/GeekShelf_API/"]
RUN dotnet restore "backend/GeekShelf_API/GeekShelf_API.csproj"
COPY . .
WORKDIR /src/backend/GeekShelf_API
RUN dotnet build "GeekShelf_API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "GeekShelf_API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "GeekShelf_API.dll"]