# Build and publish the API.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["AppointmentBooking.Api.csproj", "./"]
RUN dotnet restore "AppointmentBooking.Api.csproj"

COPY . .
RUN dotnet publish "AppointmentBooking.Api.csproj" \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Run the published API on HTTP port 8080 inside the container.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .
USER $APP_UID

ENTRYPOINT ["dotnet", "AppointmentBooking.Api.dll"]
