# The games

## guess

The original EDX's Terminal Number Game. A number from 1 to 6 is picked at random; you have 3 attempts. After a wrong guess you're told whether it was too high or too low. Anything that isn't a number, or is outside 1 to 6, doesn't use up an attempt. Each win adds to **Classic wins**.

## hilo

A six-sided die is rolled. Call whether the next roll will be **higher** (`h`) or **lower** (`l`).

- A right call adds one to your streak.
- A tie (the same number again) is safe: no gain, no loss.
- A wrong call ends the run.

`q` stops the run and keeps your streak. Your longest run is your **best streak**.

## code

Codebreaker, also known as Bulls and Cows. The secret is four **different** digits (0 can be first). You have 10 tries. After each try:

- **●** a bull: a right digit in the right place,
- **○** a cow: a right digit in the wrong place,
- **·** a digit that isn't in the code.

For example, if the code is `4071` and you try `1074`: `0` and `7` are bulls, `1` and `4` are cows, so you get ●●○○. The fewest tries you've needed is your **best**. `q` gives up and shows the code.

The browser and the Python version score codes and higher-or-lower calls the same way: both are tested against the same files in `spec/`.
