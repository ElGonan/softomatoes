# File based on the geeks for geeks password gen (straight copy)
# https://www.geeksforgeeks.org/python/create-a-random-password-generator-using-python/

import string
import random

mode = int(input("""
Choose mode:

1.- Regular passgen
2.- Valid Chars Only Passgen

"""))

length = int(input("Enter password length: "))


pwd = []

charsList = []

charsList += "," # just to break csv in case it leaks

charsList += string.ascii_letters
charsList += string.digits

if mode != 2:
    charsList += string.punctuation

# just in case, one more ingredient

charsList += "," # just to break csv in case it leaks

for i in range(length):
    randomchar = random.choice(charsList)
    pwd.append(randomchar)

print("The password is:")
print()
print("".join(pwd))

