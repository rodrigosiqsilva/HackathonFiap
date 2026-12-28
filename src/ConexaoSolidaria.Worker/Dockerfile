FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/ConexaoSolidaria.Domain/ConexaoSolidaria.Domain.csproj", "src/ConexaoSolidaria.Domain/"]
COPY ["src/ConexaoSolidaria.Worker/ConexaoSolidaria.Worker.csproj", "src/ConexaoSolidaria.Worker/"]
RUN dotnet restore "src/ConexaoSolidaria.Worker/ConexaoSolidaria.Worker.csproj"

COPY src/ConexaoSolidaria.Domain/ src/ConexaoSolidaria.Domain/
COPY src/ConexaoSolidaria.Worker/ src/ConexaoSolidaria.Worker/

WORKDIR "/src/src/ConexaoSolidaria.Worker"
RUN dotnet publish "ConexaoSolidaria.Worker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
EXPOSE 8081
ENV ASPNETCORE_URLS=http://+:8081
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ConexaoSolidaria.Worker.dll"]
