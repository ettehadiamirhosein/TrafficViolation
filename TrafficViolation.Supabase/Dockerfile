FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY TrafficViolation.Supabase.csproj ./
RUN dotnet restore TrafficViolation.Supabase.csproj
COPY . ./
RUN dotnet publish TrafficViolation.Supabase.csproj \
    --configuration Release --no-restore --output /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out/ ./
ENV ASPNETCORE_HTTP_PORTS=80
EXPOSE 80
ENTRYPOINT ["dotnet", "TrafficViolation.Supabase.dll"]
