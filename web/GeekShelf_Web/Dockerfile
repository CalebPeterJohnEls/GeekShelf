FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["web/GeekShelf_Web/GeekShelf_Web.csproj", "web/GeekShelf_Web/"]
RUN dotnet restore "web/GeekShelf_Web/GeekShelf_Web.csproj"
COPY . .
WORKDIR /src/web/GeekShelf_Web
RUN dotnet build "GeekShelf_Web.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "GeekShelf_Web.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "GeekShelf_Web.dll"]