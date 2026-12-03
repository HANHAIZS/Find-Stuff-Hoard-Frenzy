# Implementation review and decisions

Both task reviews used an independent reader. No commits or publication were requested; changes remain in the live project and preexisting dirty work is preserved.

Level review: backgroundScale affecting world poses was reproduced and fixed; scale now affects UVs/pan limits only. Retained the existing corrupt-primary/valid-backup recovery required by MainMenuTests; corrected overly broad spec wording instead of changing established recovery policy. Fullscreen adaptation supersedes square surround. Source exactness has five explicitly requested prop-size exceptions; source JSON and PNGs stay unchanged.

IAP review: native readiness now waits for purchase restoration; recovery settles all known SKUs before another charge. Idle disconnects do not invent purchase failures. Native confirmation completion, including asynchronous failure, owns pending-order retirement; a durable wallet and transaction journal own exactly-once grants. Confirmation failure retains the order and retries once automatically; explicit retry/reconnect can recover later. Already-finished StoreKit transactions retire after DuplicateTransaction only when durably settled. Added known-unwritable-wallet and overflow preflight before payment.

Physical iOS sandbox purchase/product availability, Apple cancellation/deferred UX and device memory profiling remain device checks. No real purchase or server validation was performed.
