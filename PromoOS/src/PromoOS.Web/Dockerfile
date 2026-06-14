FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

RUN rm -rf obj bin

COPY ["PromoOS.Web.csproj", "./"]
RUN dotnet restore "PromoOS.Web.csproj"
COPY . .
RUN dotnet publish "PromoOS.Web.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "PromoOS.Web.dll"]