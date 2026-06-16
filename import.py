import os.path
import sys
import pandas as pd
import glob

from pandas.io.parquet import to_parquet


def csv_db():

    if os.path.isfile("../statics/lookup_table/lookup.csv") is True:
        sys.exit("sde already imported ")

    # importing the sde .csv file into pandas

    csv_files = glob.glob("*.csv")
    sde = csv_files[0]
    dataframe = pd.read_csv(sde)
    typeid = dataframe["typeID"]

    if len(csv_files) != 1:
        sys.exit("there's more than 1 csv file in this dir. make sure only the *latest* sde is present")
    else:
        print("\n\n", f"==={csv_files[0]}===", "\n\n")
        print(dataframe.head())


    # transforming the sde .csv into a lookup table
    print("\n\n", "===info===", "\n\n")


    typeid.tolist()

    dataframe.index = typeid

    print(dataframe[["typeID", "typeName"]].head())

    if os.path.isfile("../statics/lookup_table/lookup.csv") is False:
        dataframe[["typeID", "typeName"]].to_csv("../statics/lookup_table/lookup.csv", encoding="utf-8")


csv_db()