# Release Notes
> Release notes are only published in English.
The release notes are summaries of important changes and fixes in each release. 
## Release 2.1.28
Released 2027-01-01
- The length of a module with *See drawing for dimensions* is the longest way along its tracks between two end plates. Existing modules are updated once.
## Release 2.1.27
Released 2026-12-31
- A module's dimensions are taken from its drawing also when the drawing lacks a centre line, and are no longer cleared by such a drawing. Modules that already have a drawing are updated once.
- A module that a straight and a curve can't describe, such as one with more than two end plates, shows *See drawing for dimensions* and its length.
- Module drawings where a side doesn't quite meet an end plate can be uploaded.
## Release 2.1.26
Released 2026-12-28
- Module Draw gets the name of the participant each module of a meeting is registered on, who brings the module, and not only its owners.
## Release 2.1.25
Released 2026-12-20
- AI assistants can find meetings by theme, also from what the meetings' public pages on FREMO's site and Modulsyd's forum say.
- Links to meetings in FREMO's calendar are renewed when they have changed there.
## Release 2.1.24
Released 2026-12-19
- *Change log*: changes made without signing in show the user's name or *System*, *!* before a name leaves that person out, and today's changes are shown first.
## Release 2.1.23
Released 2026-12-19
- Global administrators can see who added, changed or deleted what on the new page *Change log*, linked from *Administration*.
- AI assistants can add a cargo type with a name similar to an existing one, unless the names are similar in every language or the same in one.
## Release 2.1.22
Released 2026-12-16
- The back arrow of a module and its drawing goes back to the page they were opened from.
- *Create drawing* can draw a curved module with straight long sides.
## Release 2.1.21
Released 2026-12-12
- The user settings are divided into three tabs: *Personal*, *Group memberships* and *Rights, API and MCP*. Your rights are now shown there.
- Group members: *Modules accessible in the group?* replaces *Modules excluded from the group?*, so checked now means that the modules are accessible. Existing choices are kept.
- Food restrictions are no longer part of the user settings.
## Release 2.1.20
Released 2026-12-12
- The drawing pages of modules and end profiles have *Show measures*, to show the drawing with or without its measures.
- A valid API key always works, also from an address that is blocked after calls without a valid key, and lifts the block.
- Older versions of applications that use the API no longer get your address blocked when they check whether the Registry answers.
- Global and country administrators can clear a user's block from the API with *Unlock*, as for a user who is locked out.
## Release 2.1.19
Released 2026-12-12
- New article *How Do I...?* with step-by-step instructions for common tasks, in all five languages.
- All help texts are now translated to German, Danish, Swedish and Norwegian, and several are corrected.
- AI assistants find the right help texts more often.
- *New meeting* in the groups list is shown to those who may save the group's meetings.
- API: the modules of a layout with their drawings and station tracks, and download of a module's drawing to change it and save it again.
- API: data administrators can choose the group's members, and country administrators everyone in their country who owns modules.
- A module drawing uploaded for a station updates the station's track lengths and adds the tracks it lacks.
- The API description tells that an API key is needed.
## Release 2.1.18
Released 2026-12-11
- Maintenance update.
## Release 2.1.17
Released 2026-12-11
- Module drawings with an internal end plate, where a module joins a particular other module without a standard end profile, such as the next part of a station built as several modules, can be uploaded. They were refused before.
- Module drawings can have tracks of several gauges, including mixed-gauge track, and tracks for a future extension.
## Release 2.1.16
Released 2026-12-11
- A module without a drawing can get one made from its measures, with the end profiles you choose: *Create drawing* on the module's edit page and in a layout's modules.
- The modules in a layout can get their module drawings uploaded or replaced right in the layout's modules list.
- An uploaded module drawing gets the module's name, owners, owner prefix and number from the Registry, also when uploaded again. An owner without a FREMO prefix gets the one in the drawing.
- The module drawing's icon is shown first among a module's drawings in the module lists.
- A straight module no longer shows an angle of 0º in its description.
- An empty file is reported as empty when uploaded.
## Release 2.1.15
Released 2026-12-10
- Security fix: a .NET library used for database connections is updated to fix a denial of service vulnerability (CVE-2026-128145).
## Release 2.1.14
Released 2026-12-10
- An uploaded module drawing without a main path, such as a converted SketchUp drawing, no longer clears the module's radius, angle and straight.
- When the database is slow to answer, the Registry tries to connect again, and a page that takes more than 5 seconds tells you it is still working.
- When the database doesn't answer at all, you get a page saying so and asking you to try again in a minute, instead of the page of an unexpected error. The API answers 503.
## Release 2.1.13
Released 2026-12-09
- Finland is added as a country, with its flag.
## Release 2.1.12
Released 2026-12-09
- The documentation and help pages are shown again, whatever the casing of their links.
## Release 2.1.11
Released 2026-12-09
- New meeting items default to one per participant, refundable until the last registration day, and as many as the layouts' maximum participants.
- A meeting item's price can be in euro, in the local currency or both; a currency without a price is not accepted.
- An item's descriptions are shown as being in addition to its category.
## Release 2.1.10
Released 2026-12-09
- A group can have a locality for its layout; modules in the layout are shown as stored there. Modules are added to the layout by hand.
- Group waybills include all the group's modules, also those of members whose modules are not excluded.
- A jointly owned module that one owner has registered to a meeting or added to a group's layout shows who did it, and can't be added again.
- A locality that is neither a module storage nor a meeting venue is a club room.
- The localities list can be searched on name and place; a locality without a group is shown as public.
## Release 2.1.9
Released 2026-12-08
- A group's data administrator can transfer module ownership between members of the group, and manage assistants on members' modules.
## Release 2.1.8
Released 2026-12-08
- Meeting items can be a membership, and an item can require another one, such as a member discount applied automatically.
- Accommodation and meals have a type, such as single room or lunch; shared rooms have a number of beds.
- Accommodation is offered per night, also the night before the first day and after the last day when the organiser allows it.
## Release 2.1.7
Released 2026-12-08
- Number fields with decimals accept any value; a module's width could not be saved.
- A module's measures are stored rounded, also when they come from its drawing.
## Release 2.1.6
Released 2026-12-08
- In your settings you can give your food restrictions, which are remembered for meetings.
- Saving your group settings no longer fails.
## Release 2.1.5
Released 2026-12-08
- The meeting view shows the details, accommodation and food texts and the number of participants for all meetings.
- In your settings you can see your groups, choose whether members may borrow your modules or your modules are excluded, and leave a group.
- A group's member list shows the members' cities.
- The end profiles list no longer fails when an end profile has no module standard.
## Release 2.1.4
Released 2026-12-07
- FREMO's meetings get the status Approved when FREMO has approved them, otherwise Planned.
- The meetings list can be filtered on one or more countries, or on Scandinavia or Eastern Europe.
- Arrival and departure times are only required for meetings with layouts.
- Meetings can have a nearby city, and country administrators can edit a meeting's scales.
## Release 2.1.3
Released 2026-12-07
- End profiles can be marked as the default for their scale, width and number of tracks.
- FREMO's meetings are added to the meetings every night; meetings FREMO cancels are cancelled.
- A meeting's name no longer repeats its city, venue, dates or scales: they are removed when the meeting is saved.
## Release 2.1.2
Released 2026-12-07
- Registering a person for a meeting shows the selected person's name.
## Release 2.1.1
Released 2026-12-06
- Global administrators can transfer a group's module to any person or another group, also in another country.
## Release 2.1.0
Released 2026-12-06
- API: applications can fetch the modules you may edit, auto-draw line modules from their data, and upload the checked drawings.
- Exits are no longer edited in the Module Registry: a module's exits are those of its module drawing.
- SketchUp drawings of modules can be fetched with an API key, to convert them to module drawings.
## Release 2.0.6
Released 2026-12-06
- Maintenance update.
## Release 2.0.5
Released 2026-12-05
- The meetings list shows the venue's name and place from its locality, with a map link when it has a position.
- City and venue name are hidden in the meeting form when a registered venue is chosen.
- A locality's description is written in a larger text box.
- Map links open in a new window.
- A locality's group field and the localities list column are named "Visible only to group".
## Release 2.0.4
Released 2026-12-05
- Localities have a postal name and an optional nearby city, shown as "Fagerås near Kil".
- A locality's description can be written in several languages; readers see their own language.
- Meeting pages and locality drawing pages show the venue's description.
- AI assistants get a venue's nearby city and description in their language.
## Release 2.0.3
Released 2026-12-04
- Save and other form buttons show a spinner while the form is saved.
- The modules list can be filtered and sorted by storage place.
## Release 2.0.2
Released 2026-12-04
- AI assistants can search modules through the MCP server.
- The modules list has a button that shows a station module's station.
- Module end profiles can be filtered, sorted and paged.
- Freight customer names are corrected as organisation names.
- A new cargo flow of an external station starts with quantity 1.
## Release 2.0.1
Released 2026-12-03
- Global administrators can delete end profiles; module exits with a deleted end profile get the end profile that replaces it.
## Release 2.0.0
Released 2026-12-02
- AI assistants can search the Registry through its MCP server, with your API key, and add new cargo types; see Tools.
- Your user settings have buttons that copy how to add the MCP server to common AI assistants.
- The MCP server also accepts the API key as a bearer token.
- An address is blocked for a week after two calls to the API or the MCP server without a valid API key.
- A module or locality drawing started from another module's or locality's drawing can be uploaded on its page.
- Global administrators have an Administration page, where the catalogue for drawing apps can be downloaded.
- Meetings that ended more than 180 days ago are removed, with their participants and layouts.
- Waybill texts in Dutch, Polish, French, Italian and Hungarian.
- The page without waybills tells that a station needs a region to get waybills.
- Informal German and corrected typos and translations in the help texts.
## Release 1.20.4
Released 2026-12-01
- A downloaded end profile drawing has the end profile's name from the Registry.
## Release 1.20.3
Released 2026-12-01
- An end profile drawing started from another end profile's drawing can be uploaded on the end profile page.
- The menu item Module standards is no longer highlighted on the end profile pages.
## Release 1.20.2
Released 2026-11-30
- More photos from module meetings on the start page, with captions in all languages.
## Release 1.20.1
Released 2026-11-30
- "Hall drawing" is now "Locality drawing"; its page is at /Localities/{id}/Drawing, and the old address still works.
- Downloaded locality drawings are named .locality.json; drawings saved under the old name .hall.json can still be uploaded.
- The API's catalogue has the meeting venues of the chosen country, with their locality drawings.
- API: applications can upload the locality drawing of a meeting venue, for users who may edit the venue.
- The catalogue (/api/catalogue) now requires an API key, like the rest of the API, so the same key also sends drawings back.
- The API key on the user settings page has a copy button, and the help explains how to get a key and use it in other applications.
- Uploading a module drawing sets the module's rail systems (2R/3R), measures, number of through tracks, and whether it is a duck-under, an end of line, a turntable or a signal module. Labels, note, period and speed limit are taken from the drawing where the module has none.
- A downloaded module drawing carries the module's name, labels, note, period, speed limit, owners, and stand-alone, end profile switcher, functional and landscape states from the Registry.
- Gauges are no longer entered: the module page shows the gauges read from the drawing's end profiles, and the checkboxes for normal and narrow gauge are removed.
- Module drawings are shown with their measures.
## Release 1.19.2
Released 2026-11-26
- The catalogue API states which standard an extended module standard extends, so applications can give it the end profiles of that standard.
## Release 1.19.1
Released 2026-11-26
- A new user right, may manage end profiles, lets trusted users add and edit end profiles and their drawings; only global administrators grant it.
- A new public API, POST /api/endprofiles/{id}/drawing, saves an end profile drawing, with an API key.
- Failed uploads show a message instead of a text key.
## Release 1.19.0
Released 2026-11-26
- A new public API, /api/catalogue, gives the module standards and end profiles as a catalogue for drawing apps, without API key.
## Release 1.18.6
Released 2026-11-26
- The theme US is renamed North America.
- End profiles: the width and height are taken from an uploaded drawing; the height and the reference document are no longer shown.
## Release 1.18.5
Released 2026-11-26
- Module standards: wheel profiles and couplings are chosen from lists, and a standard can accept several of each.
- Module standards can have links to their norm documents and other resources, in several languages; the list of standards shows them.
- A standard that extends another shows its rails, wheels and couplings when it has none of its own.
- Gauges and electric system are no longer part of module standards.
- Kadee and Micro-Trains couplings can be chosen for vehicles.
## Release 1.18.4
Released 2026-11-25
- A module can have a module drawing, which is checked when uploaded. A new module page shows the module and its drawing to all users.
- End profiles have a link to their reference document, a height and a width, the module standard that defines them, and a drawing, shown with its measures.
- Modules have a primary theme, Europe or US, and can have a secondary theme. Waybills follow the primary theme; the secondary theme only lets the module also be registered to layouts with that theme.
- Layouts have a main theme, and only modules with it as their primary or secondary theme can be registered.
- A module standard can be for any theme.
- Shadow yards whose modules have several standards no longer risk getting duplicate waybills.
- The back arrow on the module form returns to the list the module was opened from.
## Release 1.18.3
Released 2026-11-24
- Localities: places where modules are stored and venues of meetings, with address and GPS coordinates. A storage place used by a group is only shown to the group's members; venues are shown to everyone.
- A module can be marked as stored at a storage place in its owner's country.
- A meeting can have a registered venue in its country; the meeting page shows its address and map.
- A venue can have a hall drawing, which is checked when uploaded and can be viewed by everyone.
## Release 1.18.2
Released 2026-11-24
- The modules list can be filtered on a group: the modules the group owns and those its members own.
- In the owners filter, a group's short name also matches, and a group name followed by + also shows the members' modules, for example "mmm+".
- A group member can have their modules excluded from the group; members then can't borrow them either.
- The group members page shows the number of members, with tilted column titles to make the table narrower.
- Only global and country administrators add new persons; group member administrators add existing persons to the group.
## Release 1.18.1
Released 2026-11-24
- Country administrators edit all fields of the persons in their own country, including the users' rights to API access, uploading drawings and managing wiFREDs, delete persons, and unlock locked user accounts.
- Only a global administrator makes a user a country administrator or changes a person's country.
- The area of responsibility can only be filled in for global and country administrators.
## Release 1.18.0
Released 2026-11-24
- Adding the first package in the list of available modules to a meeting layout no longer fails with "Save failed".
- A module standard can extend another standard, and can be national, valid only in one country. The standard lists of modules and layouts show international standards and the national standards of the owners' or the meeting's country.
- Module standard themes are translated.
- The article on freight customers and freights describes how waybills are made today.
## Release 1.17.5
Released 2026-11-23
- Waybills printed per operating day give one waybill for each sending day, without an extra waybill for all the days.
- Waybills are only created and printed when the cargo exists within the years both customers are in operation.
## Release 1.17.4
Released 2026-11-23
- Waybills show the sender's days. Empty returns are daily, and returns with the same cargo have the days of their sender.
- The days set on a station's waybill are printed.
## Release 1.17.3
Released 2026-11-23
- The freight customer form for external stations no longer fails to open.
- Country administrators can delete external stations in their own country.
## Release 1.17.2
Released 2026-11-23
- Station waybills no longer include a few wrong or duplicated waybills.
## Release 1.17.1
Released 2026-11-23
- Maintenance update.
## Release 1.17.0
Released 2026-11-22
- The forms are laid out in groups of fields, with the checkboxes in their own columns. Fields keep a usable width on tablet-sized screens, and the field labels are smaller.
- Shorter labels in the module form, such as "Sections" and "Max km/h". Units are shown without parentheses.
- The vehicle form suggests values already used for keeper signature, class, manufacturer, model manufacturer and decoder type. Signatures and classes are suggested for the chosen country. Other values can still be entered.
- The keeper signature is shown in upper case while typing.
- In Swedish, German, Danish and Norwegian, the vehicle's keeper country and signature are called operator country and signature, so they aren't mistaken for the model's owner.
- Misspelled manufacturer names in vehicles are corrected, and missing keeper countries are set from the signature where it is clear.
## Release 1.16.6
Released 2026-11-22
- A customer's waybills can be filtered and sorted. Preview prints the waybills shown, and "Mark as printed" sets their print count to zero.
- Updating waybills no longer changes the print count of existing waybills.
- The cargo type and NHM code lists can be searched by NHM code or name.
- Empty year fields show "No limit", with a tooltip telling how an empty year is read.
- Dates under the front page photo are shown as year-month-day.
## Release 1.16.5
Released 2026-11-22
- The front page shows a random photo from a module meeting, with the meeting's place, country and date. Faces in the photos are blurred, so people can't be recognised.
- The station form has Is manned, Is industrial area and Has turntable.
- "Is key required?" is back in the station form: a key is needed to lock and unlock the lockable tracks. The lock key name is shown only when it is checked.
## Release 1.16.4
Released 2026-11-22
- Tracks can be marked as lockable: locked and unlocked with a key, or released and revoked by the controlling station.
- A station can have the name of its lock key, the key held at the controlling station. This replaces the checkbox "Is key required?": a key is required when the station has a lock key name and at least one lockable track (stations that had the checkbox set still count as requiring a key).
## Release 1.16.3
Released 2026-11-22
- Maintenance update.
## Release 1.16.2
Released 2026-11-21
- The Tools page links to apps for drawing modules and for planning timetables.
- The invitation mail tells that the link works for 30 days and that the user account is created when the password is set.
## Release 1.16.1
Released 2026-11-21
- Maintenance update.
## Release 1.16.0
Released 2026-11-21
- All pages are now plain web pages without a live connection: every form checks the entries as you type and stays open after saving, and lists, deletions and module registrations work with ordinary links and buttons.
- Registering modules: joining a layout is now a button, and the days between the first and last checked day are filled in when saved.
- An invited person's user account is created when the invitation is answered; the link works for 30 days.
- Leaving a form with unsaved changes asks whether to stay on the page; a form just opened no longer counts as changed.
- Security fix: vehicles, stations, tracks, modules, exits and their documents can only be changed by their owners and assistants, data administrators of the owning groups and administrators in the country; deleting a module requires its sole owner or an administrator.
- Security fix: only administrators in the person's country or of the person's group can invite a person.
## Release 1.15.29
Released 2026-11-21
- Deleting a person now removes everything that belongs to the person, after a page shows what is deleted and what is changed. Modules the person owns alone can first be transferred or deleted. Only country administrators in the person's country can delete persons.
- Security fix: module ownership can only be transferred by the owner, a data administrator of the owning group or a country administrator in the owner's country, and only global administrators transfer to another country. A group always owns a whole module.
- Owned shares are shown as fractions (1/1, 1/2) without percentages.
## Release 1.15.28
Released 2026-11-21
- The person form and your user settings check the entries as you type and stay open after saving; email and reserved loco addresses are tidied up when saved. Requesting a new password no longer needs a live connection.
- Security fix: only global administrators, country administrators in the person's country, the person themselves and the administrators of a group the person belongs to can change a person; only administrators change a person's country and user rights.
## Release 1.15.27
Released 2026-11-20
- Maintenance update.
## Release 1.15.26
Released 2026-11-20
- Adding and editing group members uses the new forms; a new member can also be made meeting administrator right away.
## Release 1.15.25
Released 2026-11-20
- The group form checks the entries as you type and stays open after saving; a group's administrators can now edit it, but only administrators can change its country (global) and domain. Removing a member is confirmed first.
- Security fix: only a group's administrators, and country and global administrators, can change the group, add members and change its layout modules.
## Release 1.15.24
Released 2026-11-20
- The module standard and end profile forms check the entries as you type and stay open after saving.
- Security fix: module standards can only be changed by global administrators.
- Leaving a form with unsaved changes asks whether to ignore them.
## Release 1.15.23
Released 2026-11-20
- A freight customer's waybills: each waybill's print settings are edited on their own page, Update and Edit are shown only to those who may edit the station, and Update shows a spinning icon and a message while the waybills are created.
## Release 1.15.22
Released 2026-11-20
- The freight customer form of a module station checks the entries as you type and stays open after saving. Its cargo flows are listed below the customer, each edited on its own page, can be cloned, and are deleted only after you confirm; deleting the customer is also confirmed.
- Administrators can move a freight customer to another station of the country.
- Colours are chosen by clicking a round swatch. A freight customer's track or area colour, and a cargo flow's other colour, are now one of the same ten colours as the regions; a colour outside them is shown as the nearest one and saved as that.
## Release 1.15.21
Released 2026-11-20
- The external station customer form checks the entries as you type and stays open after saving. Its cargo flows are listed below the customer, each edited on its own page, and a cargo flow is deleted only after you confirm.
## Release 1.15.20
Released 2026-11-20
- The external station form checks the entries as you type and stays open after saving; a saved station's region is shown but can't be changed.
## Release 1.15.19
Released 2026-11-20
- Security fix: a WiFRED throttle can only be changed by its owner or a throttle manager, and a new throttle can't take over the MAC address of an active one.
- The WiFRED throttle form checks the entries as you type and stays open after saving; a MAC address may be written with or without separators, and one already used by another throttle is shown at the field.
- Cargo and WiFRED throttle names typed in capitals only are corrected when saved, for example "STYCKEGODS" becomes "Styckegods", and station signatures follow the country's convention: "FF" in Germany, "Cst" in Sweden, Denmark and Norway.
## Release 1.15.18
Released 2026-11-19
- Security fix: cargo types can only be changed by global administrators.
- The cargo form checks the entries as you type and stays open after saving; cargo names in all languages begin with a capital, typographic quotes in them are corrected, and the years of a period may be left empty.
- An emptied number field is saved as empty, not as 0.
## Release 1.15.17
Released 2026-11-19
- Signing in and resetting a password work also when an old, unused account has the same email address.
- Region colours are chosen from coloured swatches, also in Safari, and are the standard web colours; a region's earlier shade becomes the standard colour of its name when it is saved.
## Release 1.15.16
Released 2026-11-19
- Security fix: none of a person's email addresses can be another user's sign-in address, and a user's sign-in address can't be changed to an address another person uses.
- Signing up with an address shared by several persons, or matching only part of an address, no longer creates a user for the wrong person.
- Colours can also be given by name, such as "red", and are saved as their hex code; orange and pink backgrounds get white text.
## Release 1.15.15
Released 2026-11-19
- A person can have a nickname, shown in quotation marks, also on name badges; quotation marks in names are moved to the nickname when saved.
- Names of stations, modules, freight customers, groups and meeting places are capitalised when saved, instead of refused.
- Years of a period may be given in either order and 0 means not given; years up to 2100 are accepted.
- Email and loco addresses, MAC addresses and colours are accepted in common notations and saved in a standard form.
- A person can't be registered twice with the same name and city, and a person's first email address can't be another user's sign-in address.
## Release 1.15.14
Released 2026-11-19
- In the region form, typographic quotes, dashes and pasted spaces are accepted and corrected when saved; the browser checks name and description as you type, and refuses letters other than Latin ones.
- Names with jumbled capitals, such as "SÖdeR", are corrected when saved; name forms such as "McDonald" and "O'Brien" are kept.
- Names are capitalised correctly in more languages: elisions such as "Cortina d'Ampezzo" and "Pont-l'Évêque", Dutch "IJmuiden", "McDonald", and connecting words such as Polish "przy" and Czech "v".
- Station signatures in capitals, such as "FF", and group short names such as "MEC" are accepted again.
- The letters ẞ, º and ª are accepted as ordinary text.
- After saving or deleting a person, deleting a meeting or saving a vehicle, and with the back arrow, the list opens again.
## Release 1.15.13
Released 2026-11-19
- Security fix: meetings, layouts and registrations can only be changed by those responsible for them.
- The arranging group's meeting administrators can handle all of a meeting, including deleting it while nobody is registered.
- A layout group's meeting administrators can handle their own layout, and register and cancel meeting participants.
- Meeting organisers can find and register persons from any country.
- The help texts describe who can manage meetings, layouts and registrations.
- Registering a cancelled participant again from the participant list registered the wrong person or nobody.
- Swedish only: a module meeting is called "träff" instead of "möte" throughout the texts.
## Release 1.15.12
Released 2026-11-18
- The region form checks the entries as you type, and stays open after saving so you can see what was saved.
- Region names are capitalised when saved, also when written in capitals only.
- A region's colour is chosen from Yellow, Red, Green, Blue, Brown, Black, Orange, Purple, Pink and White.
- Country administrators can add and edit the regions of their own country.
- Messages after saving are shown beside the back arrow, with an icon.
- Person names and cities are capitalised when saved; "von", "af" and similar are written in lower case.
- A validation message showed a code instead of a text.
## Release 1.15.11
Released 2026-11-18
- Freight customer pages open faster, and their back arrow returns to the right list.
- The filter fields in lists show "Enter search value".
- External station customers can be added and edited from the station's customer page.
## Release 1.15.10
Released 2026-11-18
- Security fix: only the owners of a station, their groups' data administrators and administrators can change or delete the station's freight customers and waybills. Before, any signed-in user could.
## Release 1.15.9
Released 2026-11-18
- My meetings opens faster.
- The start page tells that work is in progress and that some features may not work as expected.
## Release 1.15.8
Released 2026-11-18
- Operation locations, and the operation locations of a person or group, open faster.
- A person's operation locations in a group have a back arrow to the group's members.
- A person's operation locations require sign-in.
## Release 1.15.7
Released 2026-11-18
- My modules and the modules of a person or group open faster; cloning a module shows the result in a message that disappears by itself.
- A person's modules in a group have a back arrow to the group's members.
## Release 1.15.6
Released 2026-11-17
- Modules, Vehicles, My vehicles, Throttles and Freight customers: the filter fields are in the column headers, and the filter, sorting and page are in the address.
- Freight customers is a sortable list with filters on station and customer name.
- Modules, Vehicles, My vehicles, Throttles, Freight customers and Meetings open faster.
- The menu no longer highlights Vehicles on My vehicles, or Throttles on My throttles.
- Filtering throttles on both MAC address and owner works.
- The back arrow returns to the right list after opening a page from a list.
## Release 1.15.5
Released 2026-11-17
- Groups and External stations: the filter fields are in the column headers, and the filter, sorting and page are in the address.
- Regions, Groups and External stations open faster and keep the chosen country in the address.
- Groups without members, modules and meetings can be deleted.
- Deleting asks for confirmation on the page, and the result is shown in a message that disappears by itself.
- Sortable columns are marked with an arrow.
## Release 1.15.4
Released 2026-11-17
- Persons: the filter fields are in the column headers, and the filter, sorting and page are in the address. A new column shows when the user was last active, and can be sorted.
- Persons and group members: the status icon has a tooltip and is red for a locked out user or one who has not accepted the terms of use.
- User administration: mail to the administrators, and to users who have not signed in since a chosen date.
- Persons and user administration open faster and keep the chosen country in the address.
## Release 1.15.3
Released 2026-11-17
- Cargo types: the filter fields are in the column headers, and the filter, sorting and page are in the address, so the list can be bookmarked and shared.
- Cargo types without default wagon classes no longer match a wagon class filter.
## Release 1.15.2
Released 2026-11-17
- Print pages (waybills, empty wagon orders, tickets, name badges, wagon error cards and the throttle list) open faster.
## Release 1.15.1
Released 2026-11-16
- The start page, Terms of use, About, Contact, Release notes and the help pages load faster and work without JavaScript.
- Pages load faster for signed-in users.
## Release 1.15.0
Released 2026-11-16
- New layout: a top bar with a drop-down menu replaces the side menu, and works better on tablets.
## Release 1.14.24
Released 2026-11-16
- Waybills and other print pages no longer lose their layout after an update.
## Release 1.14.23
Released 2026-11-15
- The warning for a too large file now shows the size limit in kB.
## Release 1.14.22
Released 2026-11-15
- Only users who may edit a module or station can now upload or delete its documents.
- A station's operating instructions are now linked to the right station when uploaded.
## Release 1.14.21
Released 2026-11-15
- Saving a module or station right after deleting one of its documents no longer fails.
## Release 1.14.20
Released 2026-11-15
- Maintenance update.
## Release 1.14.19
Released 2026-11-15
- Maintenance update.
## Release 1.14.18
Released 2026-11-15
- Maintenance update.
## Release 1.14.17
Released 2026-11-15
- Sign-ins, sign-outs, lockouts and password reset requests are now logged for security monitoring, with user ids only.
## Release 1.14.16
Released 2026-11-15
- Maintenance update.
## Release 1.14.15
Released 2026-11-15
- Maintenance update.
## Release 1.14.14
Released 2026-11-15
- An error in a page no longer stops the app; a message is shown and the menu keeps working.
## Release 1.14.13
Released 2026-11-15
- Maintenance update.
## Release 1.14.12
Released 2026-11-15
- Maintenance update.
## Release 1.14.11
Released 2026-11-14
- Maintenance update.
## Release 1.14.10
Released 2026-11-14
- Maintenance update.
## Release 1.14.9
Released 2026-11-14
- Maintenance update.
## Release 1.14.8
Released 2026-11-14
- **Fix**: some Danish, Norwegian and German texts that were in the wrong language are corrected.
- The site's name is *The Module Registry* everywhere, also in the browser tab.
## Release 1.14.7
Released 2026-11-14
- **Fix**: the icons on the *nothing to display* and *not authorised* messages show correctly.
## Release 1.14.6
Released 2026-11-14
- **New** pages for unexpected errors and for maintenance, in all languages.
## Release 1.14.5
Released 2026-11-14
- **Security**: documents can only be downloaded by signed-in users.
## Release 1.14.4
Released 2026-11-14
- **Security**: the password is no longer sent in the web address when you log in.
## Release 1.14.3
Released 2026-11-14
- **API**: an empty result returns an empty list instead of *404 Not Found*.
## Release 1.14.2
Released 2026-11-14
- Maintenance update.
## Release 1.14.1
Released 2026-11-13
- **Fix** for the site not starting after the upgrade to .NET 11.
## Release 1.14.0
Released 2026-11-12
- **Upgrade** to .NET 11 and the latest versions of all components, including their security fixes.
- **API**: the documentation (OpenAPI 3.2) works again and describes all endpoints, which now only accept read (GET) requests.
## Release 1.13.9
Released 2026-11-12
- **Person search** when adding group members and registering meeting participants shows suggestions while typing, with keyboard selection. Several words, like "kar eli", must all match.
- **Country** for the person search applies as soon as it is selected, without an Ok button.
- **Meeting registration days**: no days are checked for a new registration and at least one must be chosen, days between the first and last checked day are checked, an *All days* button, and the arrival and departure times show their day.
- **Missing translations** added, for example "Not found", validation messages and some column headings.
## Release 1.13.8
Released 2026-11-12
- **Meeting registration**: organisers find the person to register by typing part of the name.
- **Country selection** is remembered on all pages, and the country list always shows the country in use.
## Release 1.13.7
Released 2026-11-12
- Maintenance update.
## Release 1.13.6
Released 2026-11-12
- **UIC vehicle numbering** page shows its content again.
## Release 1.13.5
Released 2026-11-12
- Maintenance update.
## Release 1.13.4
Released 2026-11-12
- **Component update** to latest .NET 10 patches and external dependencies.
- **Security fixes** in two indirect dependencies.
## Release 1.13.3
Released 2026-04-20
- **API authentication** now accepts the API key via the `X-API-Key` HTTP header. The existing `?apiKey=` query string parameter still works but is deprecated and will be removed in a future release. Callers should move to the header; query strings are exposed in access logs, browser history, and referrer headers.
- **Password hashing** upgraded to PBKDF2-HMAC-SHA256 with 600 000 iterations. Existing passwords are transparently rehashed on the next successful sign-in.
- **Account lockout** is now actually enforced: a locked account cannot sign in even with the correct password, and a signed-in session that becomes locked loses access. The sign-in page shows no distinguishing message to avoid leaking account state.
- **Security notifications** are sent by email when an account gets locked out due to too many failed sign-in attempts, and after a successful password change. Both arrive via the normal mail channel so the account owner learns of suspicious activity without revealing anything to a would-be attacker.
- **Security mail translations** added for Swedish, German, Danish and Norwegian for the password reset, account locked and password changed emails (subject lines and message body).
- **German translations** converted from formal *Sie*-form to informal *Du*-form across all help articles, UI help texts and resource strings, matching the informal tone already used for invitations and security mails.
- **Component update** with latest versions of extenal dependencies.
## Release 1.13.2
Released 2026-03-25
- **Component update** with latest versions of extenal dependencies.
## Release 1.13.1
Released 2026-01-09
- **Terms of Use** updated with details about how emails are handled.
- **Layout stations** can now be edited for layout specific details, for example change of name/signature and/or country.
- **Component update** with latest versions of extenal dependencies.
## Release 1.13.0
Released 2025-11-23
- **Upgrade** to .NET 10.0**
## Release 1.12.16
Release date 2025-10-22
- **Name badges** for meeting participants can now be printed.
- **Passenger tickes** now prints in the language of the selling station, e.g. the start station of the return ticket.
## Release 1.12.15
Release date 2025-08-12
- **Passenger tickets** can now be created between all layout stations with passenger traffic.
- **Module** can now be classified as *end profile swicher* aka *endevender*.
- **Layout** can now have a maximum number of participants.
- **Layout participants** list now show max number of participats if it is specified.
- **Meeting participants** list now show max number of participants, but only of all layouts have a maximum specified.
- **Registration** to meeting and layouts are now disabled when maximum participants is reached.
- **Bug fix** of deleting module fails when registered to old meeting layout.
## Release 1.12.14
Release date 2025-08-11
- **Duckunder** now included in description text for modules.
- **Drawings** can now be downloaded in the layout participation list.
- **Borrowed modules** now displays *borrowed from owner's name*.
- **Component update** of all external components.
## Release 1.12.13
Reselase date 2025-07-23
- **Waybill format** fine tuned to remove text overflow. 
- **Meeting duration and participation** now also shows weekdays.
- **Mailing** individual meeting or layout participants by clicking the email icon in the lists. Only available for meeting- and layout administrators.
- **Mailing server** changed to [Brevo](https://brevo.com) due to SendGrid has no longer a free plan and to improve fewer mails ends up in the recipient's spam folder. NOTE: This only affects *password reset* and *invitation* e-mails. 
- **Documentation** added that recommends entering freight customers only for the largest/full variant of module.
- **Security update** with latest component versions.
## Release 1.12.12
Release date 2025-07-10
- **Layout modules** per participant can now be added or edited in the layout participant list.
- **Meeting participant** list now contains registration time.
- **Participation duration** now uses abbreviated day names to save space.
## Release 1.12.11
Release date 2025-07-05
- **Upload size** for DWG-drawings and PDF-documents increased to 500 kB. SKP-drawings limited to 500kB. Note that upload of SKP-files requires special permission.
- **Uploaded file** can now be deleted.
## Release 1.12.10
Release date 2025-06-17
- **Modules list** now contains description of module based on module data and, if avaliable, links to documentation and drawings.
## Release 1.12.9
Release date 2025-06-09
- **Bug fix** mailing meeting and layout participants. Now cancelled participants don't receive emails.
- **Bug fix** of group member with *meeting administrator rights* cannot save ner meeting.
## Release 1.12.8
Release date 2025-05-07
- **Bug fix** of registration closes one day earlier than announced, issue #227. Thanks to Benny Tjäder.
- **Bug fix** of check of ownership to delete module.
- **Not authorised page** updated with overview over administrative rights to explanin resons for not having access to a page.
## Release 1.12.7
Release date 2025-03-31
- **Links** in Tools page corrected.
- **Bug fix** of issue #226: link to module ownership transfer page. Thanks to Tore Urvik for reporting this.
- **Minor corrections** of documentation.
- **External station** change of region/country blocked once created. Note added with rules for createing *external stations*.
## Release 1.12.6
Release date 2025-03-17
- **Bug fix** of *country administrator* rights to modules page.
## Release 1.12.5
Release date 2025-03-07
- **Bug fix** of some button icons not visible.
- **Bug fix** of listing operation locations for group member. Now only the owner's personal oes are listed. Thanks to Roar Børte for reporting this.
- **Bug fix** of country administrator not permitted to edit modules, operation locations and freight customers. Thanks to Roar Børte for reporting this.
## Release 1.12.4
Release date 2025-02-23
- **Modules** list now have buttons fpr direct edit of module, station and customers.
- **My modules list** now also displays *station signature* for modules that are operation locations.
- **Meeting registration** accessed before registration opens now show date for when registration opens. 
- **Help texts** got some improvements.
- **Bug fix** of deleting *external station*.
## Release 1.12.3
Release date 2025-01-30
- **Modules list** now also displays *station signature* for modules that are operation locations. Thanks to Benny Tjäder for this suggestion.
- **Fix** of the number of waybills printed when quantity type is *pieces*.
## Release 1.12.2
Release date 2025-01-15
- **Container** bearer type now limits package units to different types of containers. 
For all other types of cargo units, container package units is not available any longer.
- **Empty wagon order** will not be available for NHM-codes 8600-8699, it is rolling stock: locomotives and wagons.
## Release 1.12.1
Release date 2025-01-06
- **Bug fix** of issue with creating waybills when an operation location consists of modules with different module standards.
- **Bug fix** of issue displaying all modules as an operation location, when only the primary module should be displayed as such.
## Release 1.12.0
Release date 2025-01-01
- **Upgrade** from .NET 8.0 to .NET 9.0.
- **Waybill** improvements: you can now use any unit of cargo and it will be printed correctly on the waybill. 
Printing waybills now distinguishes between *bearers of cargo* and *non-bearer cargo*.
The changes means that several non-bearer cargo can be placed in the same wagon pocket, 
as long as the load capacity of the wagon is not exceeded. It also means that a wagon can travel to several
destinations, unloading some of its cargo at each destination.
  - for cargo in *bearers* the given *quantity* number of waybills are printed, 
  for example 5 containers will print a waybill for each container with the given cargo. 
  - for *non-bearer* cargo one waybill is printed with the given *quantity*, 
  for example 5 cubic meters are printed as one waybill.
  - if the unit of cargo is *pieces*, the waybill will use the *package type* on the waybill and print one waybill,
  for example 5 boxes of some cargo.
## Release 1.11.31
Release date 2024-12-18
- **Bug fix** of layout participant adding comment to layout planner.
- **Bug fix** of deleting a person.
- **Fix** of table layouts in *register modules* page.
## Release 1.11.30
Release date 2024-12-12
- **Layout participation** added checkbox for *brings modules after agreement* and field for *comment*.
## Release 1.11.29
Release date 2024-12-07
- **Group waybills** makes it possible to print waybills for internal freights between modules owned by a group
and its group members. Group owned modules are enabled by default, but modules owned by group members
must be added to the layout. Do that in the group member edit page.
- **Bug fix** of meeting list headers.
## Release 1.11.28
Release date 2024-11-16
- **Meeting layout waybill creation** is now changed. The number of waybills printed is the minimum of wagons 
for sending and receiving freight customer flow. Waybills for non NHM cargo is created when sender and receiver 
are in different counties.
## Release 1.11.27
Release date 2024-11-13
- **Improvement** of *user administration* page (issue #201).
- **Bug fix** of returning from edit vehicle to *my vehicles* list.
- **Bug fix** of adding wrong module to meeting layout (issue #218). Thanks to Tore Urvik for reporting this.
- **Bug fix** of displaying freight customers in some cases.
- **Bug fix** of validation messages not containing valid min and max values (issue #216). Thanks to Alexander Ehn for reporting this.
- **Bug fix** of help article about create and manage module meetings not visisble (issue #217). Thanks to Fredrik Pettersson for reporting this. 
## Release 1.11.26
Release date 2024-10-30
- **Meeting internal waybills** can now be viewed and printed even if meeting is closed for registration.
- **No waybills?** page with documentation of reasons why a station does not show any waybills is updated.
- **Password** can now also contain @, with regards to Leif Haldeberg.
## Release 1.11.25
Release date 2024-10-23
- **Bug fix** of meeting organiser could not access layout participation page.
## Release 1.11.24
Release date 2024-10-18
- **Participant registration** for meeting, layouts and modules are cleaned up. 
Users are now presented that the meeting is closed for registration.
Only the meeting organiser and administrators can still make changes.
- **Bug fix** of *junction* not having cargo customers, now it is possible.
## Release 1.11.23
Release date 2024-10-13
- **My modules** now displays buttons for *operations location* and *cargo customers* when the module is the primary operations location module.
- **Fixed** formatting issues with the meeting layout participants list.
- **Tracks** listing for operation locations now also displays *main/siding* information.
- **Module** can now also be checked as *end of line* and *signal module*.
- **Operation location** can now also be checked having a *locomotive turntable*.
## Release 1.11.22
Release date 2024-10-11
- **Bug fix** of not able to save *meeting*.
- **Bug fix** or *latest arrival* and *earliest departure* times for meeting 
should only be required when type of meeting is *module meeting*.
- **Module list** for meeting layout improved when printing, and also contains total meters of track.
- **Meeting edit** page restructured to be easier to use.
## Release 1.11.21
Release date 2024-10-09
- **Fixed** an issue where the *Waybill* button should not be visible for operation locations that has unchecked the *has cargo customers* checkbox.
- **Fixed** issue where not all *available modules* to register for a meeting layout where visible in the participants module list.
- **Added** more content in the automatically generated module/station descriptions in various lists, including the *note* content.
- **Component update** to latest versions of external components.
- **Deleting person/user** now marks the record as *deleted*. A deletion can be undone.
## Release 1.11.20
Release date 2024-10-07
- **Internal waybills** between stations/operation locations in similar layouts in same meeting now works.
- **Bug fix** of issue #211 administrators cannot see all FREMO-groups, but users can.
- **Bug fix** of issue #212 cannot transfer ownership of group owned modules.
## Release 1.11.19
Release date 2024-10-04
- **Module administration assistans** cannot longer be delegated to groups, because this is enabled by default for group members
that are permitted to administrer group members modules.
- **Module ownership** now has to be either one person, shared between persons or a single group. It is not possible to share ownerships between persons and a group. 
- **Bug fix** of issue #203 Modules appears twice when joint owned by persons and group.
- **Bug fix** of issue #207 Listing group's modules causes error.
- **Bug fix** of issue #208 Registered group modules does not appear in layout list.
- **Added** issue #204 - option to *cancel* participation in a specific layout. This option is available when
the layout is open for registration and you have removed any registered modules.
When the registration of modules is closed, the meeting organiser must be contacted to do this,
to be able to handle the consequences.
## Release 1.11.18
Release date 2024-10-01
- **Module meeting** administration guide added in documentation. The help text for the meeting edit page is also updated.
- **FAQ page** is updated.
- **Get Started page** is updated.
## Release 1.11.17
Release date 2024-09-30
- **Meeting and layout** participant listings now recognises if there are participants from different countries.
If that is the case, the participants country name and flag is also displayed.
- **Meeting and layout** participant listings now indicates which particpants that have a registered email address.
- **Meeting calender** now displays past meetings for 90 days back and is also divided per year.
## Release 1.11.16
Release date 2024-09-29
- **Layout description** now also contains layout name. This solves the problem with several layouts in the same scale at the same meeting.
## Release 1.11.15
Release date 2024-09-18
- **Meeting participant** can now only register modules if their arrival time is less that or equal to the meetings *latest arrival time with modules* and
their departure time is greather than or equal with the meetings *earliest departure time with modules*.
It this critera is not fulfilled, the participants is noted about that they are not present long time enough to register modules.
- **Operation location** (e.g. station) print view now also contains the *operating instructions*.
## Release 1.11.14
Release date 2024-09-17
- **Module list** now have module descriptions that are displayed in the selected language.
- **Operation locations** now can be marked as *junction*.
- **Fix** of label *Standard & scale* in module edit form.
## Release 1.11.13
Release date 2024-09-13
- **Operation location** summary intended for printing data about your station/operation location (issue #186).
- **Bug fix** of *meeting organiser* not have rights to add/remove participants or modules after registration closes.
## Release 1.11.12
Release date 2024-09-12
- **Meeting** arrival and departure times are now mandatory.
- **Meeting participants** list now show arrival and departure days and times.
- **Layout participants** list now also show subset selection when printing.
- **Layoyt participatns** list now show arrival and departure days and times.
- **Module ownership** transfer to person or group now made mutually exclusive.
- **Person edit** form cleaned up.
- **Selecting country** know remembers it in all pages and to next session.
## Release 1.11.11
Release date 2024-09-05
- **Meeting and layout** participants pages now easier to navigate between.
- **Layout participant list** can now be filtered to those that brings modules only or those that brings operations places only. 
Note that the *send mail* and *copy mail addresses* buttons are also filtered.
- **Station** have now a free-text field to write operating instructions.
- **Bug fix** of validation rule for *station track platform lenght*. Both empty and zero are interpreted as *no platform*.
## Release 1.11.10
Release date 2024-09-03
- **Station Tracks** edit experience now improved with compact overview and better editing.
- **Bug fix** of adding missing properties when cloning module data. Thanks to Jonas Hjelm for reporting.
- **Bug fix** of uploaded document disappears when saving module. Thanks to Jonas Hjelm for reporting.
## Release 1.11.9
Release date 2024-09-02
- **Transfer of module ownership** can now also be made from person to group and vice versa.
- **Layout module list** now shows total registered participants and modules and a short info about each module.
- **E-mail addresses** for layout participants can now also be copied by administrators to the clipboard.
- **Component update** to latest versions of external components.
## Release 1.11.8
Release date 2024-08-29
- **Bug fix** of administrators not able to change meeting data.
## Release 1.11.7
Release date 2024-08-21
- **Group members** can now be sent mails by group administrators.
- **Vehicles administrator** page now displays all vehicles in the selected country.
## Release 1.11.6
Release date 2024-08-20
- **Group members** now have new right *is meeting administrator*. 
Group members with this right may administer meetings where their group is organising the meeting or any of the layouts.
- **Clear filter** button added on pages with filtering (issue #200).
- **Security patch** of extenal components.
## Release 1.11.5
Release date 2024-08-05
- **Bug fix** of requiring non-existing *scale* when adding new modules.
- **Filtering and sorting** improved in several pages that displays many items.
## Release 1.11.4
Release date 2024-07-25
- **My Vehicles** now have more data about prototype and model, also prototype image and loco functions F0-F29.
- **My Vehicles** can now be filtered and sorted. The filter remains active until you change or remove it.
- **Component update** to latest versions of external components.
## Release 1.11.3
Release date 2024-07-15
- **My Vehicles** has relaxed validation and some fields made optional.
- **My Vehicles** import from CSV under test for eventual future release.
- **My Vehicles** can be sorted and filtered on *prototype* and *model*.
- **Component update** to latest versions of external components.
## Release 1.11.2
Release date 2024-07-03
- **Polishing off** some rough edges in the user interface for *Module* and *Module standard*.
- **Main theme** for modules, i.e. *Europe/US* now more structured in *module standards*.
- **Modules list** can now also be filtered by *scale* and *theme*.
- **Component update** to latest versions of external components.
## Release 1.11.1
Release date 2024-06-03
- **Vehicles** can now also be managed by administrators.
- **Mailing** can now also be made by administrators only to all active users in a selected country. 
- **Component update** to latest versions of external components.
## Release 1.11.0
Release date 2024-06-03
- **My Vehicles** is added. Now you can also enter data about your model locos. 
## Release 1.10.5
Release date 2024-05-13
- **Meeting waybills** can now be viewed and printed from the module registration page.
- **Bug fix** Upcoming meetings where the user is registered now visible under *my Meetings*. Thanks to Jerker Andersson for reporting this.
- **Bug fix** User can now edit meeting and layout participation, but not remove any registered modules after registration is closed.
  > NOTE: If necessary, meeting organiser can delete modules from meeting.
## Release 1.10.4
Release date 2024-05-07
- **Bug fix** of deleting module, that is part of an operational place, from meeting layout. 
Deleting a module that is part of an operational place (station) will now delete all modules within the same operational places as well as the operational places.
- **Fix** of issue #198. When a partly owned module is registerd on a meeting layout, the module will be visible
for all owners that are registered, not just the owner that registered the module to the layout.
- **Buttons** made invisible when printing page.
- **FREMO module** prefix and module number are now only available for persons with a FREMO member number.
- **Component update** to latest versions of external components.
## Release 1.10.3
Release date 2024-04-24
- **Bug fix** of mail button email link.
- **Bug fix** of printing layout internal waybills (works from 2024-04-08 16:40).
- **Component update** to latest versions of external components.
## Release 1.10.2
Release date 2024-04-06
- **Cargo** now have properties for *is express* and *requires cooling*. This will be noted on waybills, issue #197.
- **Waybill** will print *express* freights with red cargo name and have a red cross over line, issue #197.
- **Waybill** return can now be with same cargo as origin cargo. Thanks to Fredrik for the idea, issue #196.
- **Bug fix** of creating waybills to foreign external stations, now the external customers flows *imports* is respected.
- **Component update** to latest versions of external components.
## Release 1.10.1
Release date 2024-03-21
- **Mailing all participants** in a meeting or only all participants in a specific layout is now possible. 
When you click on *Send mail to all* it starts your preferred mail application and fills in all receivers as BCC (*blind carbon copy*),
that prevent you from spreading the participants email addresses to other receivers of the mail.
I also select yourself as primary receiver. Because it is an ordinary mail, you can write and attach any content you want.
  >NOTE: Only administrators including members with administrator rights in the meetings organiser group can send mail this way.
- **Component update** to latest versions of external components.
## Release 1.10.0
Release date 2024-03-19
- **Operations location** replaces the term *Station* in order to make it clear that all
types of places where timing is required should be defined as a *Operation location*. 
Documentation has also been updated to reflect this.
- **Operations location** can now have cargo customers disabled. This does not delete existing cargo customers, just disable to add new ones.
- **Translations** added for help texts for *Operation locations*.
## Release 1.9.19
Release date 2024-03-13
- **List of modules** for a meeting has layout improvements.
- **Meeting registration** information when not logged in is improved.
- **Security updates** of external components.
## Release 1.9.18
Release date 2024-03-11
- **Bug fix** of text that only shoud be visible if meeting registration is permitted.
- **Bug fix** of meeting duration for club events.
## Release 1.9.17
Release date 2024-02-26
- **Bug fix** of some links not working. Thanks to Jan Petter Kamnes for reporting this.
## Release 1.9.16
Release date 2024-02-24
- **Empty wagon order** improved and missing texts added. Fix of issue #195. Thanks to Fredrik Pettersson.
- **Security updates** of external components.
## Release 1.9.15
Release date 2024-02-21, thanks for your feedback!
- **My meetings** page added for easier way to edit meeting and layout details you are attending to.
- **User interface improvements**:
  - Easier to navigate between *modules* and *stations* pages.
  - Meeting registration now also possible on the meeting information page.
  - More descriptive text that tells you to also register in one or several meeting layouts.
- **Bug fix** of deleting *station*. It now also deletes it from past meetings.
- **Security updates** of external components.
## Release 1.9.14
Release date 2024-01-24
- **Meetings** of type *ClubEvent* or *Market* can now be given opening and closing times.
The opening times will be visible if it's a one day arrangement.
The icons for these meeting types are also fixed.
- **Bug fix** of issue #192 *Group administrators cannot create meeting*.
- **Bug fix** of meeting status tooltip, now showing what the icon means.
- **Translations** added for how to enter *external stations*.
- **Documentation** added for how to create cargo flows and waybills.
- **Printing** improvements, menu and top row will not be visible when printing any page. Also buttons are hidden when printing.
- **Buttons** now have tooltip when hovering over it.
- **Security update** to latest releases of external components.
## Release 1.9.13
Release date 2024-01-13
- **Access** to meeting registration is now resticted to users that have accepted *terms of use*.
- **Not Authorised** message now has texts added that describes possible reasons.
- **Security update** to latest releases of external components.
## Release 1.9.12
Release date 2023-12-02
- **Meeting list** now contains layout scales (only if layouts are added to the meeting).
## Release 1.9.11
Release date 2023-11-20
- **Is key required** issue #191 added for stations that require a key for loco driver to access sidings.
- **Bug fix** of #190 where waybill owner for group owned modules did not work.
- **Upgrade** to .NET 8.
## Release 1.9.10
Release date 2023-10-25
- **Security update** to latest releases of external components.
## Release 1.9.9
Release date 2023-10-17
- **Wagon Error Card** improved. Signature of issuer added.
- **Bug fix** of *empty car order* displaying German or English texts twice.
## Release 1.9.8
Release date 2023-10-15
- **Stations** can now be labelled as *harbour*. This will be used later to extend waybill matching.
- **User settings** now permits user to add their FREMO module user signature.
- **Bug fix** extends what is considerdd as valid characterns in text input fields.
- **Bug fix** of FREMO-module number format.
- **No Waybill** explanatory text is updated. This informs the reasons why waybills don't show in preview/print.
## Release 1.9.7
Release date 2023-10-14
- **Meeting** page improved: direct links to external meeting web pages, flags indicating country for meeting.
- **Waybill preview** for layout waybills now consider validity years for cargo customer/cargo flow.
- **Waybill translations** now also fully supports Polish and Hungarian. 
- **Empty Wagon Order** is now implemented (issue #167). You can print orders to request empty wagons for your outgoing freights. 
- **Buttons** now hides button text when page with under 1600 px to preserve horisontal space.
- **Bug fix** of error when saving cargo flow with incomplete data.
## Release 1.9.6
Release date 2023-10-09
- **Menu items** now organised in groups.
- **Module owners** menu item now changed to **Persons** to better reflect that a person can use the application in more ways (issue #185).
- **Waybills** now prints the owner(s) of the station as owner(s) of the waybill (issue #183).
- **Bug fix** of user status now showing all possible statuses.
- **Bug fix** of page history.
- **Bug fix** of language selector.
- **Fix** of permitted characters and capitalisation in station customer name. 
- **Fix** of language selection in waybills for unsupported languages for cargo names.
- **Time-out** improvements of user interface.
- **Delete**-button moved for *meetings* and *persons* (affects administrators).
## Release 1.9.5
Release date 2023-10-01
- **Terms of Use** updated. They hasn't been changed since the application was released and therefore needed to be updated to stay in sync with the actual use.
The changes are primarily regarding what data that is collected for persons and users plus a few other minor things to make it clearer.
**Note** than you must agree to the updated terms of use before you can continue to use the application.
- **Bug fix** of issue #188 file upload for module/station documentation not working.
## Release 1.9.4
Release date 2023-09-18
- **Region** must now be selected for station, except when the station is a shadow yard.
- **FREMO member number** now displayed in moduleowner list (available only for administrators).
- **FREMO member number** can now be entered with short four-digit or long seven-digit format. The four-digit format appends country number automatically.
## Release 1.9.3
Release date 2023-09-12
- **Bug fix** of issue #187 deleting modules registered to a meeting. Thanks to Seth Olofsson for reporting. 
- **Bug fix** of printing station specific waybills for layout. Thanks to Peter Alsén for reporting.
## Release 1.9.2
Release date 2023-09-04
- **Bug fix** of empty listbox for wiFRED owner. Thanks to Louis Michielsen for reporting this.
- **Invitation mail** German translation improved. Thanks to Detlef Born.
## Release 1.9.1
Release date 2023-08-31
- **Icons** for meeting status with explaning tootip.
- **Ownership** status also added for stations.
- **Bug fix** of module ownership transfer and assignment of assistant maintainer.
## Release 1.9.0
Release date 2023-08-30 - Milestone: Fully support for wiFRED management.
- **Language** of app can now be selected by clicking flags.
- **wiFREDs** can now be entered by FREMO members and be printed with QR-codes for marking your wiFRED. 
- **wiFRED** re-registration of deleted wiFRED now supported.
- **Module assistant** is a person that can be selected to get access to a modules maintenace without
being in a group or be a part owner of the station.
## Release 1.8.25
Release date 2023-08-28
- **wiFRED** list can now be created for printing. Includes QR-code with wiFRED data.
- **wiFRED** can now be deleted.
## Release 1.8.24
Release date 2023-08-26
- **WiFred validation** now available for wiFRED administrators.
- **Bug fix** of MAC-address validation.
- **Bug fix** of who can view and edit wiFRED data.
- **wiFRED Help** in German added.
- **Translation** improvements.
## Release 1.8.23
Release date 2023-08-25
- **Countries added**: Austria, Czech Republic, Slovakia and Hungary. 
It is now possible to add persons in these countries. NOTE: There is no translations for these countries.
- **wiFRED** registration improvements. NOTE: Currently only for test by selected users.
- **wiFRED Help** section added. Will be translated when text is final.
- **wiFRED owners** can only be persons with a FREMO member number.
## Release 1.8.22
Release date 2023-08-24
- **wiFred** registration pre-released for test by selected users.
- **FREMO** module owner prefix and member number kan now also be edited by users in *User Settings*.
- **Status icon** in module owner list now indicate kind of administrator.
## Release 1.8.21
Release date 2023-08-20
- **Bug fix** of user login email not updated when person email changed.
## Release 1.8.20
Release date 2023-08-17
- **Layouts** can now have a short name.
- **Layout waybills** for cross-border freights now have flags.
- **Waybill** format improvenments with dynamic font size for origins and destinations.
- **Bug fix** of external customer name not showed in station waybill list.
- **Bug fix** of file upload that occasionally failed saving complete document.
- **New front image** from the Milevsko-meeting 2023.

## Release 1.8.19
Release date 2023-08-16
- **Layout Vehicles** can now be retrieved in the web API.
- **Meetings API** can now be filtered on one or several countries.
- **User status** in adminstrator mode now also shows if user has created password but not yet logged in.
- **User's API-key** now is displayed in the administrators edit form for *persons*.
- **Bug fix** in API-key validation.
- **Bug fix** of issue #182 administrators can no logner register participants when no layout permits it.
- **Fix** of issue #180 replacing text with '-' when no package unit is specified.
- **Fix** of issue #181 replacing text with '-' when no loading/unloading ready time is specified.1.8.19

## Release 1.8.18
Release date 2023-08-01
- **Meetings API**: data now sorted after meeting start date.
- **Waybill preview** now faster.
- **Owner transfer** of modules can now be made to any person registered in the Module registry, also person in another country.
- **User status** now also shows if user has not accepted *Terms of Use*.

## Release 1.8.17
Release date 2023-07-29
- **Last country used** is now remembered (almost, it can be futher improved).
- **Waybill flag** now removed from layout internal waybills.
- **Bug fix** of waybill generation to/from shadow yard.
- **Bug fix** of persons name validation.

## Release 1.8.16
Release date 2023-07-27
- **Station region** can now be selected for all countries with regions defined. Thanks to Louis Michielsen for the suggestion.
- **Bux fix** of fast clock menu link when user is not logged in.

## Release 1.8.15
Release date 2023-06-02
- **Bug fix** of not registering *layout stations* correctly.
- **Meeting registration** can now be changed by administrators after meeting registration closed.
- **Module deletion** now works for administrators.

## Release 1.8.14
Release date 2023-05-20
- **Bug fix** of unhandled error submitting modules to a meeting layout.
- **Bug fix** of not all borrowable modules shows up as available.

## Release 1.8.13
Release date 2023-04-27
- **Menu** link to *fastclock* now includes user's given name if logged in.

## Release 1.8.12
Release date 2023-04-13
- **Meeting Participant** that was cancelled can now be re-registered.
- **Group Administrators** can now create a meeting with their group as organiser.

## Release 1.8.11
Release date 2023-03-25
- **Meeting information** improved.
- **Component update** to latest versions.

## Release 1.8.10
Release date 2023-03-06
- **Layout name** improved. Thanks to Erling Kjeldsen for noting this.
- **Loco Preparation Guide** corrections of typo errors and refinded translations.

## Release 1.8.9
Release date 2023-02-20
- **Waybill edit** now display correct station names. Thanks to Alexander Ehn for reporting this.
- **Loco Preparation Guide** has minor edits and format corrections.
- **Translations** added.

## Release 1.8.8
Release date 2023-02-06
- **Improved meeting registration** of modules to a layout. Some bugs fixed and improved page design.
- **Waybill design** adjustments.

## Release 1.8.7
Release date 2023-02-02
- **Track of Area** field for cargo load/unload location extended to 20 characters.
- **Cargo list** page is now paged and can be searched.
- **Bug fix** of meeting status *closed for registration* shown for meeting that does not allow registrations.
- **Bug fix** of translations for group member rights.

## Release 1.8.6
Release date 2023-01-15
- **Preliminary** added for meeting status.
- **Bug fix** to not show cancelled meeting participants as participating.
- **Bug fix** of meeting organisers and administrators not able to register anc cancel particpation after registration closing date. 
- **Component update** to latest versions available.
- **New style** for toast messages.

## Release 1.8.5
Release date 2023-01-03
- **Packaing units** added: *30' Bulk container*, *30' Tank container*, and *Trailer*.

## Release 1.8.4
Release date 2023-01-02
- **Bug fix** of waybill preview. Some waybills were duplicated, other were irrelevant.
- **Bug fix** of waybill preview error, caused by database failure. 

## Release 1.8.3
Release date 2022-12-15
- **Bug fixes** of displaying the expected waybills.
- **Component updates** to .NET 7.0.1 that fixes some Microsoft bugs.

## Release 1.8.2
Release date 2022-12-14
- **Waybills** can now be created for cargo types with NHM-code 0. These waybills will always be to or from a shadow station.
- **Meeting participation** can now be canceled. 
- **Top note** added for important messages.
- **Modules** table can now be searched and sorted on selected columns.

## Release 1.8.1
Release date 2022-12-13
- **Waybill** editing improved and hopefully more descriptive names on buttons.
- **Bug fix** of logic for updating waybills.
- **Bug fix** for displaying region of *other* station in waybills edit page.
- **Bug fix** of error when deleting station customers and station customer cargo, due to breaking changes in .NET 7.

## Release 1.8.0
Release date 2022-12-12
- **Upgrade to .NET 7**, which opens for some improvements in performance and features.
- **Module owners** table can now be sorted and searched.
- **Cargo types** table can now be sorted and searched.

## Release 1.7.13
Release date 2022-12-06
- **Waybill quantity changed**, bearer quantity are now always 1. Bearers are wagons, containers, trailers and trainsets.
- **Station delete** implemented.
- **Added robots.txt** disallowing all user-agents.
- **Techical updates** of application start-up.

## Release 1.7.12
Release date 2022-11-22
- **Bug fix** of *document upload*. Files where truncated and couldn't be read when downloaded.
Files that have this error need to be uploaded again.
- **Bug fix** to hide option to view layout modules when registration is not permitted.
- **Meeting participants** now sorted by name.

## Release 1.7.11
Release date 2022-10-26
- **Module Status** icon and title text improved. Now warns for incomplete or untested modules.
- **Documents** now opens in separate browser window.
- **Generating waybills** now also updates existing waybills when operation day changes.
- **Fix** of issue #158 by also showing station's variant in drop down list. Thanks to Benny Tjäder for suggestion.
- **Bug fix** of issue #162 to control which module that is the primary one for stations. Thanks to Benny Tjäder for bug report.
- **Bug fix** of issue #160 where both individual cargo flows and cargo customers now can be deleted. Thanks to Benny Tjäder for bug report.

## Release 1.7.10
Release date 2022-10-20
- **NHM-codes** added. Now, up to five significant digits can be selected.
## Release 1.7.9
Release date 2022-10-14
- **Security Update**: NuGet Elevation of Privilege Vulnerability.
- **Documentation** page added, which is an overview with links to other documentation content.
- -**Bug fix** of meeting not displayed as cancelled.

## Release 1.7.8
Release date 2022-10-10
- **New Waybill Design** with most label texts replaced by icons. This saves some space and maybe is better for international meetings.
- **Waybill Print** now also for individual cargo customers.
- **Main Theme** added for module standard, to be able to create waybills only for modules of same theme. The default theme is *Europe*.
- **Changed Waybill Generation**, where no waybills from your station's customers TO other module stations are created.
- **Language** on waybills improved by adding *package unit prepositions* and adding missing translations.
- **External stations** now can be given an international name if it differs from its domestic name.
- **External stations** can now be deleted by administrators.

## Release 1.7.7
Release date 2022-10-08
- **Login** now stays on the page you log in from and not redirects you to the start page.
- **Meeting Registration** now have a list of participants that meeting administrators can see, that makes editing participants easier.
- **Available Modules** for meeting participant is now divided in *My Modules* and *Other modules*.
- **Origin** for *empty return* waybills is now without region colouring, because the waybill will only be used when the station is present at the meeting.
- **Bug fix** of waybill quantity, quantity unit and package unit. It is now from the *receiver* and not the *sender* of cargo.
- **Wagons vs. Trainsets** on waybills is now changed if quantity unit is greater that one to *Trainset with X Wagons*.
- **Wagon Class** on waybills now displays the receiver's required class, and not the senders.
- > NOTE: Based on feedback from Benny Tjäder and Michael Bunka, there will be some future reworking on the definitions of:

## Release 1.7.6
Release date 2022-10-07
- **Quantity** is now displayed on the waybill including the unit of quantity. 
Quantity and quantity unit is set in the freight customers cargo flow. 
For example, a waybill can be of *10 m<sup>3</sup>*, which means that several waybills may go with one wagon.
- **Bug fix** of waybill sending days.
- **Bug fix** of colorization of waybill *track or area colour*. All freight customer cargo flows are also cleaned up of duplicated *track or area colour* settings.
- **Component update** for typeahed search fields.

## Release 1.7.5
Release date 2022-10-06
### Waybill Improvements
- **Changed size** from 52 mm width to 48 mm, you now print 12 waybills per page instead of previous 10.

Options to set for each waybill in your freight customers list:
- **Empty return** waybills can now be created. Just check *Has empty return* for the selected waybill.
- **Number to print** can now be set for each waybill. Set to zero disables printing.
- **Print per operating day** is now possible. The waybill will be printed according the union set of operating days given for 
the origin and destination freight customers cargo flow.

> NOTE: Printing options adds up. Number to print x operating days x 2 for empty returns.
## Release 1.7.4
Release date 2022-10-03
- **Bulk** added as goods packaging unit.
- **Food** has now a separate entry in meeting description.
- **Module list** added for overview.
- **Bug fix** of downloaded file names. Removed trailing spaces so they can be opened in appropriate app.

## Release 1.7.3
Release date 2022-10-01
- **Group member** may give permission that group members may borrow his/her modules for module meetings.
- **Module owners** now shows up in module registration page for a meeting layout.
- **Bug fix** of deleting freight customer cargo flow. Related waybills will now also be deleted.

## Release 1.7.2
Release date 2022-09-29
- **Meeting Specific Waybills** disabled until feature is changed and tested.
- **Extended Menu** with links to *loco- and wagon card app* and *fast clock app*.
- **Bug fix** of meeting info, where venue was missing.

## Release 1.7.1
Release date 2022-09-05
- **Waybill design** slightly improved.

## Release 1.7.0
Release date 2022-09-04

This is a major release with an improved **waybill** handling. 
Many thanks to Fredrik Petterson, a Swedish FREMO-member, that suggested waybill handling similar to *Yellow Pages*.
In this release, this goal is partly implemented.
- **Customer Waybill** can now be generated for your freight customers. These are saved for later. 
The generation matches all your existing freights with freights at other module stations in the same scale, plus all external stations.
In upcoming releases of the Module Registry, you will be able to edit waybills for return freights, printed count etc. and also create additional waybills.
- **Waybill printing** is now possible. In this release, you can print all waybills for your station.
In upcoming releases, you will also be able to print each freight customer separately, and select what to print etc.

## Release 1.6.21
Release date 2022-08-29
- **Sender Email** now verified so that invitations and password reset mails is not likely to end up in your spam folder.
- **Freight Customer Waybills** has now the first step implemented: to be able to generate waybills for each freight customer.
These waybills will be saved for that customer.

## Release 1.6.20
Release date 2022-08-25
- **Bug fix** of password validation when containing 'W' or 'w'. Thanks to Detlef Born.
- **Bug fix** module meeting status.

## Release 1.6.19
Release date 2022-08-22
- **Meeting Registration** now displays message if you try to register too early.
- **Alerts** are now styled in a consequent way.

## Release 1.6.18
Release date 2022-08-21
- **Meeting Registration** feedback for non-logged-in site visitors is improved, with instructions to how register.
- **Layout Registration** can now be disabled for registration by users of the Module Registry.
If all layouts in a module meeting are disabled for registration, the meeting will never appear to be open for registration.
- **Layout Help** is updated to reflect the new features introduced for meeting track layouts.

## Release 1.6.17
Release date 2022-08-19
- **Help texts** corrections and additions.
- **Formatting** fixes in tables and other places.
- **Contact Person** added for *layout*.
- Further preparations for the forthcoming waybill functionality.

## Release 1.6.16
Release date 2022-08-18
- This release is a preparation phase for the forthcoming waybill functionality.

## Release 1.6.15
Release date 2022-08-17
- **Meeting** can now be flagged as *internal* for the organizing group. 
Only logged in group members will see this meeting and can register.
- **Meeting Status** extended and show now if meeting is *open* or *closed* for registration.
A meeting is closed for registration when all layouts are closed for registration.

## Release 1.6.14
Release date 2022-08-16
- **Menu items** previously publicly visible are now accessible only for logged in users.
- **FAQ** page added.
- **Text content** formatting improved for better readability.
- **Meeting** views are splitted over several pages: 1) meeting details, 2) layout details and 3) participants and registered modules.
- **Meeting** *isFremo* checkbox replaced with selecting a *group domain*, for example FREMO if the meeting is a FREMO-meeting.
- **Layout** can now be described in detail using *markdown*.
- **Completed translations** of all help- and information texts, except for *Terms of Use* that will continue to be in English only.

## Release 1.6.13
Release date 2022-08-15
- **Meetings** can now be described with additional free texts for *details* and *accommodation* using *markdown*.
> NOTE that similar functionality will be added soon for individual *meeting layouts*.
- **Operation Days** drop down menu now displays days in order, with the most common ones first, and the rest by the first day (issue #148).

## Release 1.6.12
Release date 2022-08-09
- **Get Started** page added.
- **Help texts** for module meeting related things are now translated to all the supported languages.
- **API** extended with *layout* thematic operation period.

## Release 1.6.11
Release date 2022-08-06
- **End profile** is now the new term for previous *module gable*. 
Thanks to Gino Damen, Klaus Weibezahn, and Dirk Witvrouwen.
The change is made not only in the user interface, but in all code and in the database.

## Release 1.6.10
Release date 2022-08-04
- **Users** can now edit their *email address* and *city of residence* under **Settings**.
- **User rights** can now be changed by a country administrator when editing module owners form. 
- **Locked out user** can now be reset by a country administrator when editing module owners form.
- **Bug fix** of missing translations of *cargo packaging units*.

## Release 1.6.9
Release dare 2022-07-17
- **Security update** with latest patches from Microsoft.

## Release 1.6.8
Release date 2022-06-12
- **Bug fix** of issue #154 freight customers for external stations causing error. Thanks to Robert Halvarsson for reporting this.
- **Bug fix** of issue #142 group administrator cannot edit member's station customers. Thanks to Anders Östvall for reporting this.
- **Country and Flags** in external stations freight customer list only shows when all countries are shown.
- **Station List** now display *variant* or *package* label for the module associated with the station.

## Release 1.6.7
Release date 2022-06-10
- **API Improvements** where users with API-access now can retrieve their API-key at the **Settings** page.
The routing is also improved. Currently the API supports *meetings* and *cargoes*.
- **Sorted Lists** of modules, stations, end profiles and module standards.
- **Reserved Loco Addresses** assigned by FREMO can now be entered for a *person*. Issue #152.
These addresses will be reserved for the person when registering for a meeting layout.
- **Help Texts Update** and some translations to all supported languages.

## Release 1.6.6
Release date 2022-06-07
- **Representative station** for a *region*, which will be origin or destination of cargo for that region (issue #143).
- **List boxes data** optimized by using database views instead of *Entity Framework* complex queries.
- **Server Timeout** increased from 3 to 10 minutes, so the request to *Reload* should happen more infrequently.
- **Norwegian** now have the correct language code NB (and not NO), that will make the user interface to display in Norwegian bokmål.
- **Language Select** is now possible to override your browser's request language settings. Append *?culture=XX* to the url, where XX is the two-letter ISO language code.
The following languages are supported: 
  - DA=Danish, 
  - DE=German, 
  - EN=English, 
  - NB=Norwegian (bokmål),
  - SV=Swedish.
  > Example use German: https://moduleregistry.azurewebsites.net/?culture=DE
- **Selected Language** is now stored in cookie and overrides your browser's request language settings. 

## Release 1.6.5
Release date 2022-05-01
- **Drop down menu** now shows on screens up to 1280 px. 
- **External stations** for user's country now show up directly without need for selecting country.

## Release 1.6.4
Release date 2022-04-27
- **Module angle** now has one decimal.
- **Persons modules** now sorted alphabetical.
- **Bug fix** in cloning module data, *straight* value was not cloned.

## Release 1.6.3
Release date 2022-04-26
- **Statistics** per country of usage.
- **Waybills** now also generated to/from station modules not present in a layout.
- **Waybills** now prints *quantity* of *packaging unit* when type of quantity is *pieces*.
- **Wagon class** added in cargo customer overview.
- **Tool-tip** for *module status* added.
- **Missing translations** added.


## Release 1.6.2
Release date 2022-04-05
- **Landscape season** added for modules. Issue #129.
- **Deletion of module meeting** can now be made by an *administrator*, and only if no modules are registered. 
Deletion also requests confirmation to avoid deletions by mistake. Issue #128.
- **Waybills created in own window**. Issue #135.
- **Updated Readme** to reflect status in April 2022.

## Release 1.6.1
Release date 2022-02-28
- **Optimized waybill printing** where printing for a specific station only contains relevant waybills and no duplicates printed for other stations.
- **Region colour** for shadow stations destination and origin removed, because these are considered as a station in the layout.

## Release 1.6.0
Release date 2022-02-27
- **New meeting registration** is ready.
- **Waybills** can now be printed again for layout stations.

## Release 1.5.2
Release date 2022-02-11
- **Content security policy** updated.
- **PDF documents** now opens directly when clicked. Drawing files still needs to be downloaded before opening.
- **Start page** image lesser in height.
- **Loco preparation guide** updated. You find it under the **Tools** menu.

## Release 1.5.1
Release date 2022-01-24
_ **Packaging units** added: *bundles*, *big sacks* and *rolls*.
- **Bug fix** of issue #138 Wrong station name in cargo station list.
- **Bug fix** of issue #139 Back-button causes app to crash.

## Release 1.5.0
Release date 2022-01-15
- **Upgrade to .NET 6.0**, which has long time support to at least 2024.
- **Re-factored** to C# 10 syntax.
- **Bug fix** of file upload of documents and drawings.
- **Translations** for *Tools* page and *Loco preparation guide*.

## Release 1.4.11
Release date 2022-01-13
- **Loco Preparation Guide** translated to German and Swedish.
- **Bug fix** of Invitation button in Module owners page.

## Release 1.4.10
Release date 2022-01-10

**This release is starting point for implementing an improved module meeting registration.**
**Therefore, meeting registration is temporarily disabled until new functionality is implemented.**

Other features in this release are:
- **Tools** added to menu, with a page containing useful links to tools and documentation to improve the quality of module meetings.
- **Meeting info** now visible for anyone, also non registered visitors to the Module Registry.

## Release 1.4.9
Release date 2021-10-20
- **Styling update** to Bootstrap 5.1.3.
- **Extended user status** added to *Module owners* list.
- **Viewing regions** is now selectable per country.
- **Viewing stations** with cargo customers is now selectable per country, and content has been restructured to be more consistent.
- **No waybills to print** now shows information for what you need to get waybills printed.
- **Repented invitation** now updates user's registration time.
- **Fixed** issues with Font Awesome not accessible from CDN.

## Release 1.4.8
Release date 2021-10-05
- **Bug fix** of failing email validation when saving person's data.
- **Bug fix** of getting back to country list of persons when saving person's data.

## Release 1.4.7
Release date 2021-09-27
- **Immediately** added as *cargo ready time*. Thanks to Urban Johansson for the idea.
- **Security headers** applied for improved security of the application.

## Release 1.4.6
Release date 2021-09-15
- **H0-US end profiles** added.
- **Group owned modules** can now be submitted to meetings by *group administrators* or group member that *may borrow the group's modules*. The latter is a new checkbox for group members.
- **Waybill typography** improved and *import agent* and *export agent* are now translated to origin and destination languages.
- **Bug fix** of making group-owned module to a station.

## Release 1.4.5
Release date 2021-09-06
- **Cargo names** now also supported for Italian and French.
- **Waybills** now contain track or area for load and unload if this is specified for the cargo customer or cargo flow.
- **Bug fix** of issue #125 can't edit other member modules, even as group data administrator. Tanks Lars Ljungberg for reporting this.

## Release 1.4.4
Release date 2021-09-05
- **End profile list** are now sorted by scale and end profile name.
- **Cargo flow** help text and field labels updated to better describe the meaning of the fields.
- **Cargo lists** now shows NMH-code and is sorted in NHM-code order. 
Read more about [NHM-codes](https://uic.org/freight/freight-IT/article/nhm).
- **Meeting dates** cannot be changed if any modules are registered or after seven days before first day of meeting. Help text is updated with this restriction.
Only *country administrators* will then be able to change dates.
- **Italy** added as country but no language support.
- **Bug fix** of group member administrator creating new persons in other countries to add to group.
- **Bug fix** of issue #122 creating new persons to add to a group. Thanks to Jérômee Chavel and Lars Ljungberg for reporting this.
- **Bug fix** of issue #123 creating new meeting. Thanks to Jérômee Chavel and Lars Ljungberg for reporting this.
- **Bug fix** of available modules for registration in meeting layout. Previously not all available modules were shown due to module visibility restrictions.
- **Bug fix** of user rights to modify group member.

## Release 1.4.3
Release date 2021-09-04
- **Updated help** for modules.
- **Bug fix** of adding group members.

## Release 1.4.2
Release date 2021-09-03
- **Meeting status** is colorized.
- **Meeting dates** cannot be changed more that 7 days, to permit minor date changes, but prevent reusing an old meeting as a new meeting.
- **Waybill sending days** now displayed in language of origin station.
- **Service release** with latest .NET security patches and bug fixes.

## Release 1.4.1
Release date 2021-09-03
- **Waybill improvements** where *days*, *loading and unloading instructions* has been added, and the visual appearance is better.

## Release 1.4.0
Release date 2021-09-03
- **Waybill print** for specific meeting layout.
- **Waybill print** for specific station in meeting layout.

## Release 1.3.1
Release date 2021-09-02
- **Bug fix** of issue #109 access to editing meeting layouts. Thanks to Fredde Pettersson for reporting this.

## Release 1.3.0
Release date 2021-08-18
- **List of modules** registered for a meeting layout can now be seen by any meeting participant.
- **External stations and freight customers** can be added by any user in their country of residence.
- **Improved name validation** of persons, modules etc.
- **SketchUp drawings** can be uploaded by selected users.
- **Bug fix** of adding cargo flow to station customer.
- **Service release** with latest .NET security patches and bug fixes.

## Release 1.2.19
Release date 2021-08-11
- **Bug fix** of access to listing group members modules and stations. Thanks to Stefan Kloppenburg for reporting this.
- **Improved editing of cargo flow** by moving buttons up and adding new cargo flow at the top, and option to clone existing flow. Thanks to Stefan Kloppenburg for suggesting this.

## Release 1.2.18
Release date 2021-08-09
- **Delete layout from meeting**, issue #105, is now added. Thanks to Fredde Pettersson for reporting this.
- **Password reset** show failed when actually successful. Thanks to Stefan Kloppenburg for reporting this.
- **Improved group list** now directly loads groups for user's country.
- **Bug fix** of #106 broken invite-link for group members.

## Release 1.2.17
Release date 2021-08-03
- **Number of through track** for *modules* can now be zero (thanks to Jonas Hjelm).
- **Max track speed** is raised to 350 km/h (thanks to Jonas Hjelm, a TGV enthusiast).
- **Overhead wire** feature can now be set to *planned* (thanks to Jonas Hjelm).

## Release 1.2.16
Release date 2021-07-29
- **Edit Station Customer** is improved and corrected.

## Release 1.2.15
Release date 2021-07-28
- **Packaging unit** can now be specified for a freight customer's cargo flow.
- **Module Registration Closing Date** added for *meeting layout*.
- **Password confirmation** improved with new message if confirmation fails.

## Release 1.2.14
Release date 2021-07-27
- **Improved validation** of names, where some words now are considered valid with lower case initial letter.
- **Service release** with latest .NET security patches and bug fixes.

## Release 1.2.13
Release date 2021-07-17
- **Available modules** for a meeting layout now displays all modules in each package.
- **Invitation mail** now clarifies that the app is not suitable for small screens.

## Release 1.2.12
Release date 2021-07-12
- **Administrators** can now add modules to a meeting also after registration end date.
- **Bug fix** of file upload of larger files than 512 kB.
- **Translation fixes** of missing or added translations.
 
## Release 1.2.11
Release date 2021-06-23
- **User's API-key** now change after confirmed password reset.
- **User's login email** now synched after changing person's email.
- **Start page content** for logged in user is changed. Release notes are now accessible via a link.

## Release 1.2.10
Release date 2021-06-17
- **Service release** with latest .NET security patches and code cleanup.

## Release 1.2.9
Release date 2021-06-12
- **Width** can now be specified for modules.
- **Length** of modules is now calculated as the sum of *straight* and *curved* lengths.
There is a new optional *straight* length field. The *length* field is now read-only.
- **Trainset** added as a *quantity unit*, and it is also possible to specify *max length* of the trainset.
- **Improvements** of some user interface functionality.

## Release 1.2.8
Release date 2021-06-11
- **Other Wagon Class** can now be specified for each station customer's *cargo flow* if you want to override the default classes for the *cargo type*.
- **Transfer Module Ownership** make it possible to transfer part or whole ownership of a module to another person. You can only transfer your own ownership and it cannot be undone.
- **Bug fix** of resetting password for persons with more than one email address.

## Release 1.2.7
Release date 2021-05-26
- **Bug fix** of displaying cargo names for station customers.
- **Improved** meeting participant registration and cancellation.
- **Improved** German translations. Thanks to Stefan Kloppenburg.
- **Improved** English translation. Thanks to Daniel Jung.

## Release 1.2.6
Release date 2021-05-17
- **Bug fix** of viewing meeting details.

## Release 1.2.5
Release date 2021-05-15
- **Is Stand-Alone** added for modules. 
This should be checked for modules that have legs enough to stand for themselves.
The default is that a module is stand-alone.
- **Delete** of cargo customer now asks to confirm delete or cancel the action.

## Release 1.2.4
Release date 2021-05-14
- **Register group owned modules** to a meeting layout can now be made by any person that is a data administrator of the group.
This fixes issue #93. Thanks to Fredrik Petterson for noticing this.

## Release 1.2.3
Release date 2021-05-10
- **Module names** must now be unique for each owner. Either *name* or *name* and *variant* must be unique for each owner. 
A *name* without a *variant* is unique, so you can't have the same *name* with *variant*. All modules with same *name* must all have a *variant*.
This also fixes the error of registering some modules to a meeting's layout.
Thanks to Fredrik Petterson for testing and reporting this.
- **Bug fix** of issue #91 where cloning a module failed.
- **Bug fix** of issue #90 error when displaying groups. Thanks to Benny Tjäder for reporting this.
- **Bug fix** of issue #89 when removing module from meeting layout. Thanks to Benny Tjäder for reporting this.
- **Bug fix** of listing *cargo* due to missing translations. It is now required to translate cargo names into all supported languages.
Thanks to Jens Ehlers for reporting this.

## Release 1.2.2
Release date 2021-05-05
- **Station freight customers** overview now improved so you have everything on one page, issue #86. Thanks to Fredrik Pettersson for insist on this.

## Release 1.2.1
Release date 2021-05-05
- **Registration of modules** for a *layout* is ready to use. 
The *meeting organizer* can register any person's modules, and a normal *user* can register its own modules.

## Release 1.2.0
Release date 2021-05-03
- **Registration of persons** to module meetings. The *meeting organizer* can register any person from any country, and a normal *user* can register themselves.
- **Registration of modules** for a *layout* is in **preview**. It does not yet save registered modules.
- **Browning groups** is improved for users that can see groups in different countries.

## Release 1.1.5
Release date 2021-04-30
- **Bug fix** of issue #83 *error when viewing group modules*. This fix also made FREMO-name of group modules display correctly.

## Release 1.1.4
Release date 2021-04-29
- **Meeting** summary information view added. Also publicly available. The *meeting* edit view now only available for authorized users. 
- **Latest registration date** for modules added for layouts. Each layout in a meeting can have different dates.
- **Make station** now gets a default name of associated module, but you can change it.
- **Module standards** page now made public.
- **Module end profiles** page now made public and with improved add/edit for administrators.
- **Cargo types** page now made public.
- **Regions** page now made public.
- **Document download** now working. You can download all documentation file types.

## Release 1.1.3
Release date 2021-04-28
- **Make station** button added on the *module* edit form to make it more obvious that it has to be a station to add *tracks* and *freight customers*. 
Thanks to Seth Olofsson for notifying about this problem.
- **Freight customer** documentation corrected. Thanks to Fredrik Petterson to notifying this.
- **Bug fix** issue #81 viewing stations from group list. Thanks to Benny Tjäder for reporting this.
- **Bug fix** of visibility of data for administrators regarding *modules*, *stations* and *freight customers*.

## Release 1.1.2
Release date 2021-04-26
- **Better data visibility** which means that FREMO members will see all groups, group members and modules within the FREMO domain, regardless of country.
- **Delete station customer** is now possible. 
- **Delete group member** is now possible.
- **Bug fix** of issue #77 *Checkboxes linked together*. Thanks to Dag-Cato Skårvik for reporting this.
- **Bug fix** of issue #78 *Remove cargo flow*. Thanks to Benny Tjäder for reporting this.

## Release 1.1.1
Release date 2021-04-22
- **Freight Customers** overview including supplied and consumed cargo types.
- **Bug fixes** in external *freight customers*.

## Release 1.1.0
Release date 2021-04-21
- **External stations** to describe real world stations with *freight customers* and *cargo flow*.
- **Component update** to latest releases.

## Release 1.0.6
Release date 2021-04-19
- **Add group member** from other country, issue #52.
- **Help texts** added for *person*, *group*, *cargo types* and *meeting*.
- **Page headings** now contains a *back*-button and a *help*-button if a help text is available.
Layout of heading is also improved.

## Release 1.0.5
Release date 2021-04-17
- **Group Domain** can now be set for groups by administrators only. Currently, the *FREMO* domain is available.
Later, extended *data visibility* will be added for groups in the same domain.
- **Track Direction** now replaces *Is scheduled*. It is now possible to define a track as unidirectional. Thanks to Jürgen Riedl for the idea.
- **Modules** can now be a part of a *station*. The system ensures that there is at least one module linked. Thanks to Benny Tjäder for the idea.
- **Delete** of a module is now possible if a number of conditions are met. They are checked on the *delete*-page.
- **Help texts** improved and corrected.
- **Module list** graphical improvements showing *variant* or *box label*.
- **Api** for fetching *cargo types* with translated names in supported languages. You need a personal *API key* to test it.

## Release 1.0.4
Release date 2021-04-15
- **Help texts** are now available in English for editing *modules*, *stations* and *station customer*. It's for evaluation by users before going further.
- **Back button** are now available on the pages for editing *modules*, *stations* and *station customer*. It's for evaluation by users before going further.
- **Cargo flow** colouring is improved,  issue [#64](https://github.com/tellurianinteractive/Tellurian.Trains.ModulesRegistryApp/issues/64). Thanks to Fredrik Petterson for the idea.
- **Variant/Box label** now is displayed in *modules* lists, issue [#61](https://github.com/tellurianinteractive/Tellurian.Trains.ModulesRegistryApp/issues/61). Thanks to Benny Tjäder for the idea.
- **Bug fix** of issue [#59 Cannot edit station data](https://github.com/tellurianinteractive/Tellurian.Trains.ModulesRegistryApp/issues/59).

## Release 1.0.3
Release date 2021-04-14
- **Bug fix** of issue [#55 Cannot edit station cargo or cargo customers](https://github.com/tellurianinteractive/Tellurian.Trains.ModulesRegistryApp/issues/55).

## Release 1.0.2
Release date 2021-04-13
- **Users** can now see more data: *groups* that you are member of and non-private *modules*, *stations* and *freight customers* in these groups.
- **Visibility** for *modules* means that the module owner now can select if other users should see it. Thanks to Thomas Woditsch and others for this suggestion.
> NOTE that *visibility* is currently only implemented for *private* and *group members*, and *group members* is default.
- **Theme** free text added for *layout*.
- **Cargo units** *trailer* and *container* added. Thanks to Alexander Ehn for this suggestion.
- **Loading/unloading** ready time can now be set to *not applicable*.
- **Web API** for *meetings* with *layouts* is available.
- **API key** access to *web API*. Users that want to try it out can request a personal *api key* through the FREMO forum.

## Release 1.0.1
Release date 2021-04-12
- **Validation** improvements of *regions*, *station customers* and *station customer cargo flow*.
- **Bug fix** of issue #45 *The password reset link does not work*. Thanks to Alexander Ehn.
- **Contributing** guidelines updated.

## Version 1.0.0
Release date 2021-04-11

Module and station management are now feature complete, so it's time to release the first version.
- **Freight Customers** for *stations* can now be added and maintained.
- **Cargo Flow** for each *freight customer* can now be added and maintained.

## Release 0.9.5
Release date 2021-04-09
- **Bug fix** of user registration. Users may now create a password again. Thanks to Seth Olofsson for reporting this.

## Release 0.9.4
Release date 2021-04-07
- **Menu** made more compact.
- **Bug fix** of editing *stations*.

## Release 0.9.3
- **Regions** in countries can now be defined. They are intended for cargo origins and destinations outside a *layout*. 
- **File upload** improved user experience.
- **Contribution guidelines** added [here](https://github.com/tellurianinteractive/Tellurian.Trains.ModulesRegistryApp/blob/master/CONTRIBUTING.md).

## Release 0.9.2
Release date 2021-04-01
- **Stricter validation** of text in fields where only ordinary text should be written.
- **File upload** maximum file size now checked and aborted if file exceeds the limit.
- **Component update** to latest releases.

## Release 0.9.1
Release date 2021-03-31
- **Upload** of *AutoCad* drawings of modules and PDF-documentation of modules and stations.

## Release 0.9.0
Release date 2021-03-30
- **Meetings and Layouts** now available.
- **Bug fixes** of missing translations.

## Release 0.8.9
Release date 2021-03-28
- **Exits** new name of end profiles in module edit form.
- **Bug fix** of issue #23 adding group owned stations.
- **Bug fix** of rounding length and speed for modules.
## Release 0.8.8
Release date 2021-03-24
- **Cargo types** added with a first set of common items, translated to supported languages and coded according to NHM.
Administrators can edit and add cargo types. You should provide all translations. 
- **Easier to invite** group member to become user.

## Release 0.8.7
Release date 2021-03-24
- **Database schema** changed. Thanks for idea from Jürgen Riedl.
- **Navigation improvements** between group members modules and stations.
- **Added east/west** direction of module entry. [Read more...](https://github.com/tellurianinteractive/Tellurian.Trains.ModulesRegistryApp/wiki/Module-Entries-and-Reachable-Tracks)
- **Bug fix** of missing module drop-down in station edit form.

## Release 0.8.6
Release date 2021-03-22
- **Service release** with internal changes only. No functional changes. Please, report any problem!
- **Added message** in user settings for logged in users.
- **Bug fix** of rights in managing group owned modules.

## Release 0.8.5
Release date 2021-03-21
- **Password reset** info added on start page.
- **Adding stations** now are more strict. There must be a module first in order to extend it as a station.
- **Countries** added: now persons in UK and NL can be added. No NL translation yet, though.
- **Bug fix** of issue #11 misaligned field. Thanks to Alexander Ehn.
- **Update** of system components.

## Release 0.8.4
Release date 2021-03-20
- **Bug fix** of issue #7 when saving new modules. Thanks to Johan Dahlgren.
- **Bug fix** of language in user invitation mail. 
- **Type of Cargo** can now be managed in all supported languages.
- **NHM-codes** levels 1 and 2 imported to classify *type of cargo*.

## Release 0.8.3
Release date 2021-03-16
- **Bug fix** of error when adding *module end profiles*.
- **Validation** added for *module end profiles*.
- **Changed** layout for adding *module end profiles* and *station tracks*.

## Release 0.8.2
Release date 2021-03-11
- **Password reset** attempts are limited to a few times, and after that nothing will happen.

## Release 0.8.1
Release date 2021-03-10
- **Area of Responsibility** for administrators on contact page to help users to find the right administrator. 
- **Group Membership** for groups that administrator also administer are now shown.
- **About** page now contains links to find out more.
- **Password reset** now available under *User settings*.
- **Bug fix** of adding new person.

Thanks to Daniel Bergkvist for the ideas to improve this information.
## Release 0.8.0
Release date 2021-03-09
- **Group Member Administrator** can now add members to a group.
- **Group Data Administrator** can now add and edit all group members *modules* and *stations*.
- **Group Data Administrator** can now add and edit the groups *modules* and *stations*.

## Release 0.7.3
Release date 2021-03-09
- **Bug fix** of invitation and registration.
- **Bug fix** of invitation language when not supported in Azure.

## Release 0.7.2
Release date 2021-03-07
- **Contact page** now shows all administrators and in which country they are located.
- **Bug fix** of wrong message shown when saving unmodified *module* or *station* (thanks to Daniel Bergkqvist).
- **Bug fix** of search person for adding as group member.
- **Improved translations** (thanks Jérôme Chavel for German suggestions).
- **Improved navigation** with new buttons to quicker find your way around.

## Release 0.7.1
Release date 2021-03-06
- **Stations** and **Tracks** are now validated when user edits.
- **Modules** can be cloned for easier create similar modules.
- **FREMO Owner Prefix** can now be entered for FREMO members. 

## Release 0.7.0
Release date 2021-04-05
- **Stations** and **Tracks** can now be added and edited.
- **Note** as a free text is added on module.
- **Signal Feature** which may be *No*, *Optional* or *Fixed*. Replaces **Is Signal**.
- **Overhead Line Feature** which may be *No*, *Optional*, *Only Posts* or *Fixed*. Replaces **Catenary Description**. 
Any notes on type of catenary should be entered in new *Note* field.
- **Max Speed** of trains passing module is added. When the module is added to a *layout*, the max speed can be lowered but not exceeded.
- **Version** and **Box Label** fields for *modules* are now mutual exclusive. Only one of the two fields may be entered.
- **Bug fix** of module represents year. (Thanks to Jérôme Chavel).

## Release 0.6.0
Release date 2021-03-04
- *Terms of use* updated.
- User now required to accept *terms of use* in order to use application.
- Additional data about modules: *catenary description*, *number of sections* and *end plates* with *direction* and *end profiles*.
- Administration of *end profiles**.

## Release 0.5.1
Release date 2021-02-28
- Bug fix of *password policy* (thanks to Daniel Bergqvist).
- Password policy translated and formatted for better readability.
- Less content in *module standard* list so lines don't break.

## Release 0.5.0
Release date 2021-02-27
- Administrators can now add and edit modules.
- Edit group member now works.
- List any person's modules now works.
- Additional improvements of style.

## Release 0.4.2
Release date 2021-02-26

- Upgraded to Boostrap 5.
- Upgraded to Font Awesome 5.
- Toasts showing action results for *save* and *delete*.
- Additional styling of lists and forms.
- Improved user rights filtering on content.

## Release 0.4.1
Release date 2021-02-25

- Improved appearance of forms.
- Added *variant* and *box label* to *module*.
- Some minor bug fixes.

## Release 0.4.0
Release date 2021-02-23

- User can now view, create and edit *personal modules*.
- Administrators can now add and edit *module standards*.
- The most common *scales* are added.
- All *functional*- and *landscape* states are implemented.

## Release 0.3.0
Release date 2021-02-21

- Added user permission filtering to all services.
- Prepared services and database for adding modules.
- Start page for logged in users now shows *release notes*.

## Release 0.2.4
Release date 2021-02-20

- Improved user login status.
- Improved module owner state.
- Added user permissions filtering to *PersonService*.
- Bug fix of password policy (thanks to Uwe Stegemann).
- Correct app name for making browser shortcut (thanks to Uwe Stegemann).

## Release 0.2.3
Release date 2021-02-19

- Inviter of person is now always the logged in user.
- Invitation text is refined.

## Release 0.2.2
Release date 2021-02-19
- Added translations to German and Norwegian.
- Invitation now sent in receiver's language.
- Added confirmation of sent invitation.
 
## Release 0.2.1
Release date 2021-02-18

Added invitation of persons, mail sending and confirmation with setting password.

## Release 0.2.0
Release date 2021-02-15

- Removed dependency of *Azure Active Directory B2C*. 
User validation is now made against the users in the database.
- Added preliminary *Terms of Use*.
- Improved user interface for selecting country.

## Release 0.1.3
Release 2021-02-12

- Improved editing.

## Release 0.1.2
Release 2021-02-08

- Added some administrative functions only available for administrators.

## Release 0.1.1
Release 2021-01-15

- Release for verifying that the cloud setup is working and that users can sign on.
