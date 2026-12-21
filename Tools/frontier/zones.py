"""The twenty lands of the frontier, west to east, with what each holds. Shared by the frontier's build scripts."""
ZONES = [
    ("CAN", "Canada", "Canada"),
    ("USA", "United States", "The United States of America"),
    ("MEX", "Mexico", "Mexico"),
    ("LAC", "Latin America", "Latin America and the Caribbean without Mexico and Brazil (Argentina, Colombia, Barbados, Puerto Rico, Trinidad...)"),
    ("BRA", "Brazil", "Brazil"),
    ("GBR", "Britain", "The United Kingdom (England, Scotland, Wales, Northern Ireland)"),
    ("EU27", "European Union", "A country of the European Union (Spain, France, Germany, Italy, Portugal, Sweden, Poland, Greece...)"),
    ("AFR", "Africa", "An African country (Nigeria, South Africa, Egypt, Senegal, Morocco...)"),
    ("REU", "Turkey to Central Asia", "Europe outside the EU without Britain and Russia, Turkey, Ukraine, the Caucasus, Central Asia (Norway, Switzerland, Serbia, Albania, Turkey, Ukraine...)"),
    ("MEA", "Middle East", "The Middle East without Saudi Arabia, Turkey and Egypt (Israel, Iran, Iraq, Lebanon, the Emirates, Palestine...)"),
    ("SAU", "Saudi Arabia", "Saudi Arabia"),
    ("RUS", "Russia", "Russia"),
    ("IND", "India", "India"),
    ("SAS", "South Asia", "South Asia without India (Pakistan, Bangladesh, Sri Lanka, Nepal, Afghanistan)"),
    ("CHN", "China", "China and Hong Kong"),
    ("SEA", "South-East Asia", "South-East Asia (Indonesia, Philippines, Thailand, Vietnam, Malaysia, Singapore)"),
    ("TWN", "Taiwan", "Taiwan"),
    ("KOR", "Korea", "South Korea"),
    ("OCE", "Australia and the Pacific", "Australia, New Zealand and the Pacific islands"),
    ("JPN", "Japan", "Japan"),
]
IDS = [z[0] for z in ZONES]
NAMES = {z[0]: z[1] for z in ZONES}
# option names for Jev, which reads them: words, not codes
WORD = {"CAN": "canada", "USA": "united_states", "MEX": "mexico", "LAC": "latin_america_and_caribbean", "BRA": "brazil", "GBR": "united_kingdom", "EU27": "european_union",
        "AFR": "africa", "REU": "rest_of_europe_and_central_asia", "MEA": "middle_east", "SAU": "saudi_arabia", "RUS": "russia", "IND": "india", "SAS": "rest_of_south_asia",
        "CHN": "china", "SEA": "south_east_asia", "TWN": "taiwan", "KOR": "south_korea", "OCE": "australia_and_pacific", "JPN": "japan"}
# the coarse region of social/people.json limits what a person's land can be
REGION = {"us": ["USA"], "europe": ["GBR", "EU27", "REU", "RUS"], "south_asia": ["IND", "SAS"], "east_asia": ["CHN", "TWN", "KOR", "JPN"],
          "row": ["CAN", "MEX", "LAC", "BRA", "AFR", "REU", "MEA", "SAU", "RUS", "SAS", "SEA", "OCE", "GBR", "EU27", "IND", "CHN", "TWN", "KOR", "JPN"]}
