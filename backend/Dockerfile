FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["AssignmentSystem.Api/AssignmentSystem.Api.csproj", "AssignmentSystem.Api/"]
RUN dotnet restore "AssignmentSystem.Api/AssignmentSystem.Api.csproj"
COPY . .
WORKDIR /src
RUN dotnet build "AssignmentSystem.Api/AssignmentSystem.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "AssignmentSystem.Api/AssignmentSystem.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "AssignmentSystem.Api.dll"]
