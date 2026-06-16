import datetime
import pandas as pd
import json

time_date = datetime.datetime.now()

dataframe = pd.read_json("../api/responses1.json")

def id_to_items():
    contract_ids = dataframe[["contract_id"]]

    print(contract_ids.head())

id_to_items()

