// Each tab stores its unsent changes. Retrying after a lost acknowledgement is safe.
export function examDraft(room, key, write, active) {
    const saved = new Map();
    let pending = [];
    let syncing;
    function load(answers) {
        saved.clear();
        for (const answer of answers) saved.set(answer.questionId, answer.optionId);
    }
    load(room.draft);
    const pendingKey = key + ':pending';
    function persist() {
        if (pending.length) sessionStorage.setItem(pendingKey, JSON.stringify(pending));
        else sessionStorage.removeItem(pendingKey);
    }
    function valid(change) {
        return room.questions.some(q => q.id === change?.questionId && q.options.some(o => o.id === change.optionId));
    }
    try {
        const stored = JSON.parse(sessionStorage.getItem(pendingKey));
        if (Array.isArray(stored)) pending = stored.filter(valid);
        const legacy = JSON.parse(localStorage.getItem(key)) ?? {};
        for (const [id, optionId] of Object.entries(legacy)) {
            const change = {questionId: Number(id), optionId, expectedOptionId: null};
            if (valid(change) && !saved.has(change.questionId) && !pending.some(c => c.questionId === change.questionId))
                pending.push(change);
        }
        persist();
        localStorage.removeItem(key);
    } catch { /* The server draft is available even with storage disabled. */ }

    function selected(id) {
        return pending.findLast(change => change.questionId === id)?.optionId ?? saved.get(id) ?? null;
    }
    function choose(questionId, optionId) {
        const expectedOptionId = selected(questionId);
        if (expectedOptionId === optionId) return;
        pending.push({questionId, optionId, expectedOptionId});
        persist();
    }
    async function drain() {
        while (active() && pending.length) {
            const change = pending[0];
            try {
                await write(change);
            } catch (error) {
                if (error.status === 409) error.questionId = change.questionId;
                throw error;
            }
            if (!active()) return;
            saved.set(change.questionId, change.optionId);
            pending.shift();
            try { persist(); } catch { /* A retry checks the last accepted value. */ }
        }
    }
    function flush() {
        syncing ??= drain().finally(() => { syncing = undefined; });
        return syncing;
    }
    function acceptServer(answers, conflictingId) {
        load(answers);
        if (conflictingId !== undefined) pending = pending.filter(c => c.questionId !== conflictingId);
        try { persist(); } catch { /* Continue in memory when storage is full. */ }
    }
    return {choose, selected, flush, acceptServer, hasPending: () => pending.length > 0};
}
