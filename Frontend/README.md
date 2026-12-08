# ThingTracker frontend

A minimal Angular prototype for registering, signing in, creating lending requests, and managing incoming, outgoing, and active loans.

## Run locally

1. Start the `ThingTracker` authentication API on `https://localhost:7041`.
2. Start the `ThingTrackerAPILayer` API on `https://localhost:7205`.
3. From this folder, run `npm install` once and then `npm start`.
4. Open `http://localhost:4200`.

The Angular development proxy forwards auth requests to port 7041 and account requests to port 7205. No backend CORS changes are needed. Both APIs still need their existing database and Cloudinary settings configured for the related features to work.
