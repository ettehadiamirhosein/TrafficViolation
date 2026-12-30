FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY TrafficViolation.Web/TrafficViolation.Web.csproj TrafficViolation.Web/
RUN dotnet restore TrafficViolation.Web/TrafficViolation.Web.csproj
COPY TrafficViolation.Web/ TrafficViolation.Web/
RUN dotnet publish TrafficViolation.Web/TrafficViolation.Web.csproj \
    --configuration Release --no-restore --output /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out/ ./
ENV ASPNETCORE_HTTP_PORTS=80
EXPOSE 80
ENTRYPOINT ["dotnet", "TrafficViolation.Web.dll"]
