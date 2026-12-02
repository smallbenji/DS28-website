export function parseEnvFile(text) {
    const values = {};

    for (const line of text.split(/\r?\n/)) {
        const match = /^\s*([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(.*?)\s*$/.exec(line);
        if (!match) continue;

        values[match[1]] = match[2].replace(/^(["'])(.*)\1$/, "$2");
    }

    return values;
}

export function toHtml(text) {
    if (!text || !text.trim()) return null;
    if (/<[a-z][\s\S]*>/i.test(text)) return text;

    const escape = value => value
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;");

    return text
        .split(/\n{2,}/)
        .map(block => block.trim())
        .filter(Boolean)
        .map(block => `<p>${escape(block).replace(/\n/g, "<br>")}</p>`)
        .join("");
}

export function formatBoards(boards) {
    if (!boards.length) return "Ingen tavler fundet.";

    return boards
        .map(board => `- id ${board.id}: ${board.title}${board.isArchived ? " [arkiveret]" : ""} (${board.cardCount} kort)`)
        .join("\n");
}

export function resolveColumn(columns, columnId, columnTitle) {
    const known = columns.map(column => `${column.id}=${column.title}`).join(", ");

    if (columnId != null && columnId !== "") {
        const match = columns.find(column => String(column.id) === String(columnId));
        if (!match) throw new Error(`Kolonnen ${columnId} findes ikke. Kolonner: ${known}`);
        return Number(match.id);
    }

    const wanted = String(columnTitle ?? "").trim().toLowerCase();
    if (!wanted) throw new Error(`Angiv columnId eller column. Kolonner: ${known}`);

    const match = columns.find(column => column.title.trim().toLowerCase() === wanted);
    if (!match) throw new Error(`Kolonnen "${columnTitle}" findes ikke. Kolonner: ${known}`);

    return Number(match.id);
}

export function resolveTagIds(tags, tagIds) {
    if (!Array.isArray(tagIds) || tagIds.some(id => !Number.isInteger(id) || id <= 0)) {
        throw new Error("tagIds skal være en liste af positive heltal fra get_board.");
    }
    const known = new Set((tags ?? []).map(tag => Number(tag.id)));
    const result = [...new Set(tagIds)];
    if (result.some(id => !known.has(id))) throw new Error("Et eller flere tags findes ikke på tavlen. Brug tag-id'er fra get_board.");
    return result;
}

export function matchUser(users, wanted) {
    const query = String(wanted ?? "").trim().toLowerCase();
    if (!query) throw new Error("Angiv et navn eller en email som ansvarlig.");

    const exact = users.filter(user =>
        `${user.firstName} ${user.lastName}`.trim().toLowerCase() === query
        || String(user.email ?? "").toLowerCase() === query);

    if (exact.length === 1) return exact[0];

    const candidates = (exact.length ? exact : users)
        .map(user => `${user.firstName} ${user.lastName} <${user.email}>`)
        .join(", ");

    if (exact.length > 1) throw new Error(`"${wanted}" matcher flere brugere: ${candidates}`);
    if (candidates) throw new Error(`"${wanted}" matcher ingen brugere præcist (forslag: ${candidates}).`);
    throw new Error(`"${wanted}" matcher ingen brugere.`);
}

export function formatBoard(board) {
    const lines = [
        `Tavle: ${board.title} (id ${board.id})${board.isArchived ? " [arkiveret]" : ""}`,
    ];

    if (board.isDeveloperBoard) lines.push("Udviklertavle");
    if (board.description) lines.push(board.description);

    lines.push("", "Kolonner:");
    for (const column of board.columns) {
        lines.push(`- id ${column.id}: ${column.title}${column.isDoneColumn ? " (færdig)" : ""}`);
    }

    if (board.colors?.length) {
        lines.push("", "Farver:");
        for (const color of board.colors) {
            lines.push(`- ${color.name}: ${color.color}`);
        }
    }

    lines.push("", "Tags:");
    if (!board.tags?.length) lines.push("- (ingen)");
    for (const tag of board.tags ?? []) {
        lines.push(`- id ${tag.id}: ${tag.name} | farve ${tag.color ?? "ingen"}`);
    }

    lines.push("", "Kort:");
    if (!board.cards.length) lines.push("- (ingen)");

    for (const card of board.cards) {
        const column = board.columns.find(candidate => String(candidate.id) === String(card.columnId));
        const meta = [`kolonne ${column?.title ?? "?"} (id ${card.columnId})`];
        const priority = Number(card.priority ?? 0);
        const assignees = (card.assignees ?? []).map(user => `${user.firstName} ${user.lastName}${user.completedAt ? " (klarmeldt)" : ""}`);

        if (priority > 0) meta.push("høj prioritet");
        if (priority < 0) meta.push("lav prioritet");
        if (card.dueDate) meta.push(`frist ${card.dueDate}`);
        if (card.color) meta.push(`farve ${card.color}`);
        if (card.tags?.length) meta.push(`tags: ${card.tags.map(tag => `${tag.name} (id ${tag.id})`).join(", ")}`);
        if (assignees.length) meta.push(`ansvarlige: ${assignees.join(", ")}`);
        if (card.isEpic) meta.push(`epic: ${Number(card.epicProgress?.done ?? 0)} af ${Number(card.epicProgress?.total ?? 0)} færdige`);
        if (card.epicCardId != null) meta.push(`epic: ${formatEpic(board.cards, card.epicCardId)}`);
        if (card.pullRequests?.length) meta.push(`PR-links: ${card.pullRequests.join(", ")}`);
        if (card.waitingOn?.length) meta.push(`venter på: ${card.waitingOn.map(formatDependency).join(", ")}`);
        if (card.blocking?.length) meta.push(`blokerer: ${card.blocking.map(formatDependency).join(", ")}`);

        lines.push(`- DS-${card.id} ${card.title} | ${meta.join(" | ")}`);

        if (card.description) lines.push(`  ${card.description.replace(/\n/g, "\n  ")}`);
    }

    return lines.join("\n");
}

function formatEpic(cards, epicCardId) {
    const epic = cards.find(candidate => String(candidate.id) === String(epicCardId));
    return epic ? `DS-${epicCardId} ${epic.title}` : `DS-${epicCardId}`;
}

export function validateEpicArguments(board, cardId, isEpic, epicCardId) {
    if (isEpic == null && epicCardId == null) return;
    if (isEpic != null && typeof isEpic !== "boolean") throw new Error("isEpic skal være true eller false.");
    if (epicCardId != null && (!Number.isInteger(epicCardId) || epicCardId < 0)) throw new Error("epicCardId skal være et DS-nummer eller 0.");
    if (!board.isDeveloperBoard) throw new Error("Tavlen har ikke udviklerfunktioner slået til.");
    if (isEpic === true && epicCardId > 0) throw new Error("Et kort kan ikke både være epic og høre til en epic.");
    if (!epicCardId) return;
    if (epicCardId === cardId) throw new Error("Et kort kan ikke være sin egen epic.");

    const epic = (board.cards ?? []).find(candidate => Number(candidate.id) === epicCardId);
    if (!epic) throw new Error(`DS-${epicCardId} findes ikke på tavlen.`);
    if (!epic.isEpic) throw new Error(`DS-${epicCardId} er ikke markeret som epic.`);
}

export function formatDependency(dependency) {
    const name = dependency.isVisible ? `DS-${dependency.id} ${dependency.title}` : `DS-${dependency.id} (skjult kort)`;
    return `${name} (${dependency.isDone ? "færdig" : "ikke færdig"})`;
}

export function formatCardSearch(cards) {
    if (!cards?.length) return "Ingen kort fundet.";

    return cards
        .map(card => {
            const placements = (card.placements ?? [])
                .map(placement => `${placement.boardTitle} (id ${placement.boardId}), kolonne ${placement.columnTitle}${placement.isDoneColumn ? " (færdig)" : ""}`)
                .join("; ");
            return `- DS-${card.id} ${card.title} | ${placements}`;
        })
        .join("\n");
}

export function formatMyCards(cards) {
    if (!cards?.length) return "Du har ingen kort.";

    return cards
        .map(card => {
            const placements = (card.placements ?? [])
                .map(placement => {
                    const details = [`${placement.boardTitle} (id ${placement.boardId}), kolonne ${placement.columnTitle} (id ${placement.columnId})${placement.isDoneColumn ? " (færdig)" : ""}`];
                    if (placement.tags?.length) details.push(`tags: ${placement.tags.map(tag => tag.name).join(", ")}`);
                    if (placement.isEpic) details.push("epic");
                    if (placement.epicTitle) details.push(`epic: ${placement.epicTitle}`);
                    if (Number(placement.pullRequestCount) > 0) details.push(`${placement.pullRequestCount} PR-links`);
                    return details.join(", ");
                })
                .join("; ");
            const meta = [`placeringer: ${placements}`];
            if (Number(card.priority) > 0) meta.push("høj prioritet");
            if (Number(card.priority) < 0) meta.push("lav prioritet");
            if (card.dueDate) meta.push(`frist ${card.dueDate}`);
            if (card.waitingOn?.length) meta.push(`venter på: ${card.waitingOn.map(formatDependency).join(", ")}`);
            if (card.completedAt) meta.push("din del er klarmeldt");
            if (card.sortOrder !== null && card.sortOrder !== undefined) meta.push(`egen plads ${Number(card.sortOrder) + 1}`);
            return `- DS-${card.id} ${card.title} | ${meta.join(" | ")}`;
        })
        .join("\n");
}

export function parseCliArguments(inputSchema, pairs) {
    const properties = inputSchema?.properties ?? {};
    const args = {};

    for (const pair of pairs) {
        const separator = pair.indexOf("=");
        if (separator <= 0) throw new Error(`Argumentet "${pair}" skal skrives som navn=værdi.`);

        const name = pair.slice(0, separator);
        const raw = pair.slice(separator + 1);
        const property = properties[name];
        if (!property) throw new Error(`Ukendt argument "${name}". Gyldige: ${Object.keys(properties).join(", ") || "ingen"}.`);

        const types = [property.type].flat();
        if (raw === "null" && types.includes("null")) {
            args[name] = null;
        } else if (types.includes("integer")) {
            const value = Number(raw.replace(/^DS-/i, ""));
            if (!Number.isInteger(value)) throw new Error(`${name} skal være et helt tal.`);
            args[name] = value;
        } else if (types.includes("boolean")) {
            if (raw !== "true" && raw !== "false") throw new Error(`${name} skal være true eller false.`);
            args[name] = raw === "true";
        } else if (types.includes("array")) {
            const itemType = property.items?.type;
            const items = raw.trim().startsWith("[") ? JSON.parse(raw) : raw.split(",").map(item => item.trim()).filter(Boolean);
            args[name] = itemType === "integer" ? items.map(Number) : items;
        } else {
            args[name] = raw;
        }
    }

    return args;
}
