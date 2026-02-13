The OAuth authentication used here requires some setup in the authority provider of our choice.

Initially we've tested with Google as an authority provider.

Steps to reproduce:
1. Login to Google Cloud Console 
2. Create new project
3. Go to APIs & Services
4. Click Get Started
	- enter App name
	- enter support email
	- click next
	- select external audience
	- click next
	- enter contact email
	- click next
	- agree and finish
	- click create
5. Go to Audience in sidebar
	- add test user for testing 
6. Go to Data Access in sidebar
	- add or remove scopes 
	- add:
		- .../auth/userinfo.email
		- .../auth/userinfo.profile (not sure if necessary?)
		- openid (i believe this is necessary)
		- click update
7. Go to Clients in sidebar
	- Create client
		- select "Web application" application type
		- enter name
		- add redirect uris
			- `https://localhost:5001/signin-google`
			- `https://localhost:<other port>/signin-google`
		- copy ClientID and Client secret to relevant fields in appsettings.json
