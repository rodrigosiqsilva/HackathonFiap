FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/ConexaoSolidaria.Domain/ConexaoSolidaria.Domain.csproj", "src/ConexaoSolidaria.Domain/"]
COPY ["src/ConexaoSolidaria.Api/ConexaoSolidaria.Api.csproj", "src/ConexaoSolidaria.Api/"]
RUN dotnet restore "src/ConexaoSolidaria.Api/ConexaoSolidaria.Api.csproj"

COPY src/ConexaoSolidaria.Domain/ src/ConexaoSolidaria.Domain/
COPY src/ConexaoSolidaria.Api/ src/ConexaoSolidaria.Api/

WORKDIR "/src/src/ConexaoSolidaria.Api"
RUN dotnet publish "ConexaoSolidaria.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ConexaoSolidaria.Api.dll"]
