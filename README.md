# Appointment_Booking_API

## Run with Docker

Build the image from this directory:

```sh
docker build -t appointment-booking-api .
```

Run the API and publish its container port 8080 on local port 8080:

```sh
docker run --rm -p 8080:8080 --name appointment-booking-api appointment-booking-api
```

The API is available at `http://localhost:8080`. For example, check `http://localhost:8080/api/testing`.
