# Duplicate PR comments

Our service receives events from customers' source-control servers (pull request opened,
updated, merged, closed) and reacts to each one, for example by posting a comment on the
pull request. The servers sometimes deliver the same event more than once.

Two things are going wrong in production:

1. The service runs out of memory and restarts every few days.
2. Customers see the same comment twice on a pull request, and one customer reported a
   pull request that never got its comment at all.

**Fix it.** You have 60 minutes. Use any tools you like, including AI agents.
Ask the interviewer anything, at any time.

## What you have

| Path | What it is |
|---|---|
| `src/Dedup/EventReceiver.cs` | The current code. This is what you change. |
| `src/Contracts/` | The event, the handler and the receiver interfaces. Do not change these. |
| `data/sample.tsv` | A sample of one customer's real traffic over two days. It holds only 2% of it: we kept one event out of every 50, along with all of that event's repeat deliveries. |
| `docs/provider.md` | The source-control vendor's notes on how events are delivered. |
| `src/Replay/` | A local stand-in for production. It replays a file through your code and prints what it saw. |

```
./run.sh                    # replays data/sample.tsv
./run.sh my-own-stream.tsv  # or any file in the same format
```

Needs the .NET SDK, version 8 or later. The replay also writes every event the handler
completed to `out/handled.tsv`.

## Rules

- The service gets **512 MB** of memory. The replay runs under the same limit.
- There is one instance. Events arrive one at a time, on one thread, and the handler must
  have been called by the time `Receive` returns.
- Production creates the class named `EventReceiver` and gives it the handler.
- A replay squeezes days into seconds, so the machine's clock means nothing here.
  The only time you have is the timestamp on each event.
- `src/Replay` is yours to read and change for your own experiments. Production does not use it.

## Trying it in production

The sample is small. When you want to know how your code does on the real thing, push it
and tell the interviewer to **deploy**. They run it against several days of the customer's
full traffic and read you the production report: real events that were never handled,
duplicates that were handled, failed events that were recovered, peak memory and speed.
You can deploy as often as you like.

## What to hand in

- Working code.
- `NOTES.md`, 15 lines at most: the options you considered, what you chose and why,
  and when your choice would be the wrong one.
