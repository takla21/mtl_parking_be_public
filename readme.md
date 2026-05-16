# MTLParking - Backend

This is the source code of the server side of the mobile application MTL Parking which helps drivers find parking spots in montreal.

[Google play store](https://play.google.com/store/apps/details?id=com.takla.mtlparking)

## Requirements

Visual Studio 2022 Community 17.13.11+
.NET 9+

## How to setup to run this project locally

- Configure local CosmosDB database avoiding manipluating production data. See documentation [here](https://learn.microsoft.com/en-us/azure/cosmos-db/emulator) for more details. The download hyperlink is at the bottom of the page as of 05/10/2025.
- Install Azurite avoiding referencing production storages(Queue, Blob Container) (except for images). See documentation [here](https://learn.microsoft.com/en-us/azure/storage/common/storage-use-azurite?tabs=visual-studio%2Cblob-storage) for more details.
   - It's also recommended to install Azure Storage Explorer to manipulate that emulated storage. Go [here](https://azure.microsoft.com/en-us/products/storage/storage-explorer) for more details.
- Create an `appsettings.json` file for local configuration (Simulate Azure Configuration locally) based on the following template `appsettings.json.template`. Keep in mind, those configuration can be set as anything as long as the front knows those values and that it's used only locally.
- Create an `local.settings.json` file for azure functions configuration based on the following template `local.settings.json.template`. You could use connections keys from the emulators created previously or with prods one if you want to specifically test in prod environments.

## Architecture

### Azure schema
![Schema](./docs/MTL_Parking_backend.drawio.png)

### Summary
The server-side is mostly composed of Azure Functions (stateless). For data updates, it uses Azure resources like cron timers and queue-based processing. The API is designed this way primarily to reduce costs, assuming the app won’t have many users. If it does become popular, it might be worth setting up a standalone server to potentially lower costs and improve performance—reinitializing the database connection can be expensive.

Updating parking spots is handled by three separate Azure Functions to distribute the load between districts, especially considering the 5-minute execution limit on the Consumption Plan.

## Pipeline
There's a pipeline made with Github actions which does the following:
- Calculate current versions based on git commits (which is useful for debugging purposes).
- Build the whole project.
- Run unit tests based on xunit.
- Deploy azure functions in production.

See [build.yml](./.github/workflows/build.yml) for more details.

### Secrets

All sensitive data/keys are stored in Github secrets (Certificates, Keys, Passwords, etc...).

## Useful tip 

- If you want to do end-to-end testing with the mobile app, I suggest to use ngrok to host your server temporarily which makes it easier to connect with the phone. See [Official website](https://ngrok.com/) for more details.
