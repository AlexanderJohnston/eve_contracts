import requests
import json
import datetime

jita_id = 10000002

headers = {
    'User-Agent': 'price those blueprints!/0.1 (nom.nom.git@gmail.com; discord:nom712; eve:kiith hraal)'
}

def importing_jita():

    # grabbing data from the api to use locally
    page = 1
    while True:

        url = f"https://esi.evetech.net/latest/contracts/public/10000002/?datasource=tranquility&page={page}"


        def api_request(request_url):
            response = requests.get(url, headers=headers)
            return response

        # function which checks for rate limits
        def check_rate_limit():
            response_check = requests.get(url, headers=headers)
            rate_limit = response_check.headers.get("X-ESI-Error-Limit-Remain")
            rate_reset =  response_check.headers.get("X-ESI-Error-Limit-Reset")
            print(f"tries left this frame: {rate_limit}")
            print(f"timeframe left: {rate_reset}")

            if rate_limit == 10:
                return True
            else:
                return False

        def check_expire(request):
            expire = request.headers.get("expires")

            all_time = datetime.datetime.now()

            year = all_time.year
            month = all_time.month
            day = all_time.day
            hour = all_time.hour
            minute = all_time.minute
            second = all_time.second









        # calling the function in the api
        if check_rate_limit() == False: # and check_expire(api_request(url)) == False:

            response = requests.get(url, headers=headers)

            if response.status_code == 200:

                data = response.json()
                data = json.dumps(data, indent = 4)

                with open(f"responses{page}.json", "w", encoding="utf-8") as f:
                    f.write(data)

            else:
                print("unable to access the api with: ")
                print(f"{url}")

            if page == 31 or page > 30:
                break
            else:
                page += 1



    # defines recursive function to parse api responses
    def parsing_response(input_file):
        with open(input_file, "r", encoding="utf-8") as json_parse:

            query = json.load(json_parse)
            # print(query)


print(importing_jita())

print("done with importing!")