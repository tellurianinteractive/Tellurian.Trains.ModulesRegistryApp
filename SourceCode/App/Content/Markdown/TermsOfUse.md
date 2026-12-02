<!-- LastModified: 2026-01-09T10:25:31Z -->
### 1. Preamble
In order to use this site - the *module registry web application* - you must accept the following terms of use,
also each time the terms are changed.
This is required to conform to GDPR.

#### 1.0 Latest Changes
- **Under 2.4:** The mailservice *Twilio SendGrid* is replaced by *Brevo*.
- **Under 2.5:** New section clarifying who can send emails and how.

#### 1.1 What is GDPR?
The *General Data Protection Regulation* (GDPR) is a regulation in EU law on data protection and privacy in the European Union (EU) and the European Economic Area (EEA). The GDPR's primary aim is to give individuals control over their personal data and to simplify the regulatory environment for international business by unifying the regulation within the EU. Read more about [GDPR on Wikipedia](https://en.wikipedia.org/wiki/General_Data_Protection_Regulation).

#### 1.2 Scope
The descriptions in this document concern *The Module Registry* web application and APIs, 
hereinafter referred to as *the application*.

#### 1.3 Definitions
- **Person** is an individual that is registered as *owner of modules, throttles, rolling stock*, and/or *participant in a meeting*. 
- **User** is a *person* that has established a personal user account in the application.
- **Group** is a set of *persons* that have a reason to *manage modules collectively* and/or *arrange meetings*.

### 2. Security

#### 2.1 Passwords
The password you select must *not* be like any other password you otherwise use for sensitive or critical data.
The password must conform to the password policy valid at the time of registration. 
The administrator may require you to create a new password at any time.

#### 2.2. Cookies
Cookies are small pieces of data stored locally in your browser.
This site uses cookies for storing data about authentication and authorisations for logged in users.
The data is encrypted.
You must accept cookies from this site to be able to log in. 

#### 2.3. Data Handling
Data in *the application* is stored in an *Azure SQL Database* in *Microsoft Azure* on servers located within Europe.
The database is only directly accessible by the system administrator.

#### 2.4 Transparency
All application code for *the application* is *open source*. 
The frameworks that the code is built on are also *open source*: *.NET*, *ASP.NET*, *Blazor* and *Entity Framework*.
*The application* uses the following proprietary services: *Microsoft Azure App Services*, *Microsoft Azure SQL Database*, and *Brevo*.

#### 2.5 Emails
The application uses a mail service (currently *Brevo*) to send password reset emails and invitation emails.

All other mail buttons open the user's own mail application with email addresses filled 
in as BCC (blind carbon copy) or 
copies email addresses into the clipboard in order to paste into web mail clients.
Sending or copying emails using your own email application is only available for *administrators*.

### 3. Personal Data

#### 3.1 Collected Data
Data is collected for the purposes mentioned under 1.3.
You must agree that the following *mandatory* personal data is collected:
- First and last name.
- City and country of residence.

Non-mandatory data that may be collected:
- Middle name or initials. 
- Email addresses (required for *users*)
- Group membership including permissions in a group.
- What modules you own completely, partially or are engaged as assistant only.
- Your participations in module meetings and the modules you may register.

Additional data for registered users able to login:
- Registration time.
- Last login time.
- Last time email was confirmed.
- Last time terms of use were accepted.
- Number of failed login attempts.
- Number of failed password reset attempts.

#### 3.2 Handling personal data
In *the application* personal data is not available publicly.
- Only *logged in users* have access to data according to the rights given.
- Some users are promoted to *administrators*, and there are three levels of rights: *global*, *country* and *group*.
- Only *administrators* have access to enter and modify personal data in the context they have rights.
- Only *administrators*, *meeting organisers* and *module owners* can see any personal data and the modules owned by a person, and only in the context of their role.

This means that the visibility of personal data, including owned modules, is very restricted, without compromising flexibility. 
- Any *user* can maintain their own modules.
- A *group administrator* can add/remove members in the group and maintain all modules owned by persons who are members of the group.
- A *country administrator* can maintain groups in the country and maintain all modules owned by persons who are members of these groups.
- A *global administrator* can maintain groups in all countries and all modules.
- A *meeting organizer* can maintain all registrations of persons and modules.

#### 3.3 User Consent
A *user* with *administrator rights* may register other *persons* as owners of *modules*. 
In order to do so, the *user* must have that person's consent, and is also responsible for getting that consent.
The *user* can get this consent in several ways:
- By personal consent from the person in question.
- By specifying conditions for membership in a club or community.
- By specifying conditions for participating in a module meeting.

#### 3.4 Deleting Data
For security reasons, ordinary users cannot delete any data.
You, as an *administrator*, *must* delete data for modules and their owners within one year after a personal written request. 