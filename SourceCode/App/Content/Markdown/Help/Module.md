## Module Help
What is a module? If you have sections that must be assembled together, enter it as *one* module with a number of sections.
Typically this will be the case for a station module, but also other fixed combinations of sections should be considered as *one* module.
Only when a module section can be combined with arbitrary other modules, it should be entered as a separate module.
 
> NOTE: A *module* is not automatically a *station*. In order to add *station tracks* and *freight customers* you need to make it a *station*.
> That *station* will be linked to your module.

Besides the more obvious fields in the form, some fields need some additional explanation:
- **Name** and **FREMO no.**
You can give your module any descriptive name, it does not have to be your *FREMO owner initials*+FREMO number.
The given FREMO number will instead be combined with your *FREMO owner initials* stored in your personal data, ensuring that the module's FREMO-id will be correct.
#### Variant or Box Label
**Variant** or **Box label** are mutually exclusive. 
> **IMPORTANT: The combination of *name* and *variant* must be unique for all your modules.**
> There may be only one module *name* without *variant*, or all modules with same *name* must have a *variant*. 
- **Variant** is used when a module can be assembled in different ways 
that requires you to enter each variant as *separate* modules with *same* name 
but with different characteristics and drawings. You enter a different *variant* for each, for example *short* and *long* module versions.
- **Box label** is used in any other case, and should be the identity of the box where the module is stored. If several modules are in the same box, they should have the same *box label*.
#### Years of representation
Neither **Represents from year** nor **Represents to year** is mandatory.
- If you leave **Represents from year** empty, it means before 1900.
- If you leave **Represents to year** empty, it means *until further notice*.
#### Themes
- **Primary theme** is what the module is built for: *Europe* or *North America*. Waybills are only made between stations whose modules have the same primary theme.
Leave it empty to use the theme of the module's standard, or *Europe* when the standard is for any theme.
- **Secondary theme** is optional. It only lets you also register the module to layouts with that theme; it gives no waybills.
- **Theme note** is a free text about the module's scenery.
#### Measures
A module can be a curve, a straight or a combination of both. The length of a module is defined by:
- A **radius** and **angle** of curve part of module plus **straight** length part.
- The total **length** of the module is calculated by the application.
- You can also specify a module **width** that should be the widest part of the module.
- When the module has a **module drawing**, its measures are taken from the drawing. A module with more than two end plates, or with another shape than a straight and one curve, shows **See drawing for dimensions** instead.
#### Number of through tracks
- One through track means a single track module.
- Two through tracks means a double track module.

Modules with more than two through tracks may exist, but rather seldom and for special layouts.
#### Checkboxes
- **Is Unavailable** means that the module cannot be registered for a meeting.
- **Is Stand-Alone** means that the module can stand freely on its legs. 
- **Is Signal** means that the module is a separate signal module that can be placed with other modules 
between the signal and the station or line it protects.
- **Is Turntable** means the module has or is a turntable.
- **Is Duckunder** means that the module is suitable to use as a passage under the tracks. 
#### Visibility
You can control who can view your module and station data:
- **Private** means that only you and any *data administrator* in groups that you are a member of will be able to see your module/station.
- **Group members** means that *all members* of all groups that you are a member of will be able to see your module/station.
- **Domain members** means that *all members* of all groups you are a member of belonging to the same *domain* will be able to see your module/station.
- **All users** means that all logged-in users will be able to see your module/station.
>In all cases, only you and any *data administrator* in groups that you are a member of can modify data for your module/station. 
>When you submit a module to a meeting, the organising group's *data administrator* can also modify data for your module/station. 

#### Drawings
Under **Upload documents** on the module's edit page, you can add drawings of the module:
- **Module drawing** is a drawing from a drawing app, see [Tools](/Tools). If the module has none, **Create drawing** makes one from the module's measures,
with the end profiles you choose. A curved module can get straight long sides. You can change it in the drawing app afterwards.
- **Drawing** is a drawing in DWG-format. Users with special access can also upload one in SketchUp-format.

#### Exits and directions
Each end plate of a module represents an *exit*. You don't enter exits in the form: they are those in the module drawing.

For the directions of *station modules*, imagine that you stand at the operation place and have the module to the north of you.
Then *west* is to the *left* and *east* is to the *right*.
These directions are important when you specify the directions of *station tracks*.
