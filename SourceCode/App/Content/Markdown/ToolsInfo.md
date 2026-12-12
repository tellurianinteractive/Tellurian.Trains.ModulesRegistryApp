<!-- LastModified: 2026-12-03T00:00:00Z -->
This page contains some useful links to tools and utilities for the module meeting preparation.

#### AI Assistant (MCP)
The Module Registry has an *MCP server*, so your AI assistant, such as Claude, ChatGPT or GitHub Copilot, can search the Registry for you:
help texts, modules, module standards and end profiles, cargo types, stations, external stations and freight customers, module meetings and their venues,
for example who sends or receives a certain cargo. It can also add a new cargo type for you, after checking that no similar one exists, that the names fit on waybills and that an NHM code fits. Otherwise it only reads, and it never returns personal data.

To add it to your AI assistant, you need your API key, which you find in your [user settings](/Users/Settings?tab=rights). Add an MCP server with:
- **Address:** `https://moduleregistry.azurewebsites.net/mcp`
- **Transport:** Streamable HTTP
- **Header:** `X-API-Key` with your API key, or `Authorization: Bearer` with your API key if the assistant can only send a bearer token

For example in Claude Code:
```
claude mcp add --transport http module-registry https://moduleregistry.azurewebsites.net/mcp --header "X-API-Key: your-api-key"
```
Keep your API key secret, like a password. Assistants that can only be given an address, such as connectors in web chats, can't use it yet.

**Note:** two calls without a valid API key, missing or wrong, block your address for a week, so check the key and the header before you connect.

#### Loco Preparation Guide
This [guide](/tools/locopreparationguide) tells how to prepare your locos at home or club before travelling to the meeting.

#### Make Wagon- and Loco Cards Online
There are several resources and ways to create wagon- and loco cards. 

The [online app](https://wagoncardapp.azurewebsites.net/) makes it really easy to create and print such cards in A6L format, suitable for most H0 meetings.
These cards have a clean and easy to read design that saves ink/toner. 
The cards contain basic information about a vehicle, suitable for most module meetings. 
Cards can be printed in several languages.

#### Fast Clock in the Cloud
This is a [fast clock](https://telluriantrainsclocksappserver.azurewebsites.net/) 
that always is available and doesn't require local installation.
It supports most European languages, and has more useful features than any other fast clock. Learn more:
- Read the [frequently asked questions](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/Frequently-Asked-Questions)
- Check out the [administrators manual](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/Administrators-Manual)
to learn more about all features and how to run your own clock at a module meeting.
- Check out the [open API guidelines](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/API-Guidelines) 
how to integrate the clock with your own applications.


#### Module Draw
[Module Draw](https://victorious-ocean-0a8bfd603.4.azurestaticapps.net/) is an app for drawing modules and their end profiles, localities, and layouts for a specific meeting, directly in the browser.

#### Timetable Planner
[Timetable Planner](https://happy-island-09315cf03.7.azurestaticapps.net/) is an app for planning the timetable of a module meeting's layout, directly in the browser.

#### Wagon Error Card
When a wagon does not meet the required standards, the wagon is often taken out of operation.
The owner of the wagon can be notified by an *error card* put in the waybill/schedule pocket.

Here you can print such *error cards* in two variants:
- [Black text on white background](/tools/wagonerrorcards/true), suitable for printing on red or pink coloured paper.
- [White text on red background](/tools/wagonerrorcards), suitable for printing on white paper. Uses more ink or toner.


