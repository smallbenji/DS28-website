<template>
    <UDashboardPanel id="my-cards">
        <template #header>
            <UDashboardNavbar title="Mine kort">
                <template #leading>
                    <UDashboardSidebarCollapse />
                </template>
                <template #right>
                    <UButton to="/board" color="neutral" variant="outline" icon="i-lucide-columns-3" label="Til tavlerne" />
                </template>
            </UDashboardNavbar>
        </template>

        <template #body>
            <div class="flex max-w-5xl flex-col gap-4">
                <div class="grid grid-cols-2 overflow-hidden rounded-lg border border-default sm:grid-cols-4">
                    <button
                        v-for="(quick, index) in quickFilters"
                        :key="quick.key"
                        type="button"
                        class="flex flex-col gap-0.5 border-default p-3 text-start transition-colors hover:bg-elevated/50"
                        :class="[
                            quickFilter === quick.key ? 'bg-primary/10' : '',
                            index % 2 === 1 ? 'border-s' : '',
                            index >= 2 ? 'border-t sm:border-t-0' : '',
                            index === 2 ? 'sm:border-s' : ''
                        ]"
                        :aria-pressed="quickFilter === quick.key"
                        @click="quickFilter = quick.key"
                    >
                        <span class="flex items-center gap-1.5 text-xs text-muted">
                            <UIcon :name="quick.icon" class="size-3.5" />
                            {{ quick.label }}
                        </span>
                        <span class="text-2xl font-semibold tabular-nums" :class="quick.key === 'overdue' && quick.count > 0 ? 'text-error' : 'text-highlighted'">{{ quick.count }}</span>
                    </button>
                </div>

                <div class="flex flex-wrap items-center gap-2">
                    <UInput v-model="search" icon="i-lucide-search" placeholder="Søg i titel eller DS-nummer" class="w-full sm:w-72" />
                    <USelect v-model="boardFilter" :items="boardItems" class="w-full sm:w-52" aria-label="Tavle" />
                    <UTabs v-model="grouping" :items="groupingItems" :content="false" size="sm" class="w-full sm:w-auto" />
                    <UCheckbox v-model="includeCompleted" label="Vis klarmeldte og færdige" />
                </div>

                <UAlert
                    v-if="grouping === 'order'"
                    icon="i-lucide-grip-vertical"
                    color="neutral"
                    variant="subtle"
                    :title="isFiltering ? 'Ryd søgning og filtre for at ændre rækkefølgen.' : 'Træk kortene, eller brug pilene, i den rækkefølge du vil tage dem. Rækkefølgen er kun din og ændrer ikke tavlerne.'"
                />

                <div v-if="loading && cards.length === 0" class="flex flex-col gap-3">
                    <USkeleton v-for="index in 4" :key="index" class="h-16" />
                </div>

                <UEmpty
                    v-else-if="groups.length === 0"
                    icon="i-lucide-party-popper"
                    :title="cards.length === 0 ? 'Du har ingen åbne kort.' : 'Ingen kort passer til filtrene.'"
                    :description="cards.length === 0 ? 'Kort, hvor du er ansvarlig, dukker op her.' : undefined"
                />

                <section v-for="group in groups" v-else :key="group.key" class="overflow-hidden rounded-lg border border-default">
                    <button
                        type="button"
                        class="flex w-full items-center gap-2 bg-elevated/50 px-4 py-2 text-start"
                        :class="{ 'border-b border-default': !collapsed.has(group.key) }"
                        :aria-expanded="!collapsed.has(group.key)"
                        @click="toggleGroup(group.key)"
                    >
                        <h2 class="text-sm font-semibold" :class="group.key === 'overdue' ? 'text-error' : 'text-highlighted'">{{ group.label }}</h2>
                        <span class="text-xs text-muted">{{ group.cards.length }}</span>
                        <UIcon :name="collapsed.has(group.key) ? 'i-lucide-chevron-right' : 'i-lucide-chevron-down'" class="ms-auto size-4 text-muted" />
                    </button>
                    <div v-if="!collapsed.has(group.key)">
                        <MyCardRow
                            v-for="card in group.cards"
                            :key="card.id"
                            :card="card"
                            :today="today"
                            :busy="completingId === Number(card.id)"
                            :orderable="group.key === 'order' && !isFiltering"
                            :can-move-up="group.cards.indexOf(card) > 0"
                            :can-move-down="group.cards.indexOf(card) < group.cards.length - 1"
                            :drop-indicator="dropTarget?.id === Number(card.id) ? dropTarget.position : null"
                            @open="openCard"
                            @toggle-completion="toggleCompletion"
                            @move="moveCard"
                            @dragstart="onDragStart(card)"
                            @dragover="onDragOver($event, card)"
                            @drop="onDrop($event, group.cards)"
                            @dragend="onDragEnd"
                        />
                    </div>
                </section>
            </div>

            <BoardCardModal v-model:open="cardOpen" :board-id="cardBoardId" :column-id="cardColumnId" :card="openedCard" :can-manage="openedCard !== null" />
        </template>
    </UDashboardPanel>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from "vue";
import { useToast } from "@nuxt/ui/composables";
import type { MyCardDto } from "@/types";
import BoardService from "@/Services/BoardService";
import { useBoardStore } from "@/Stores/BoardStore";
import { useMeStore } from "@/Stores/MeStore";
import { useNotify } from "@/lib/notify";
import BoardCardModal from "@/Components/Board/BoardCardModal.vue";
import MyCardRow from "@/Components/Board/MyCardRow.vue";

type Grouping = "deadline" | "board" | "status" | "order";
type QuickFilter = "all" | "overdue" | "week" | "waiting";

const boardService = new BoardService();
const boardStore = useBoardStore();
const meStore = useMeStore();
const notify = useNotify();
const toast = useToast();

const cards = ref<MyCardDto[]>([]);
const loading = ref(false);
const includeCompleted = ref(false);
const search = ref("");
const boardFilter = ref("all");
const grouping = ref<Grouping>("deadline");
const quickFilter = ref<QuickFilter>("all");
const collapsed = ref(new Set<string>(["finished"]));
const completingId = ref<number | null>(null);
const draggedId = ref<number | null>(null);
const dropTarget = ref<{ id: number; position: "before" | "after" } | null>(null);
const today = ref(currentDate());
let dateRefresh: ReturnType<typeof setInterval> | undefined;

const cardOpen = ref(false);
const cardBoardId = ref(0);
const cardColumnId = ref(0);
const openedCardId = ref<number | null>(null);
const openedCard = computed(() => boardStore.SelectedBoard && Number(boardStore.SelectedBoard.id) === cardBoardId.value
    ? boardStore.SelectedBoard.cards.find((card) => Number(card.id) === openedCardId.value) ?? null
    : null);

const groupingItems = [
    { label: "Deadline", value: "deadline", icon: "i-lucide-calendar" },
    { label: "Tavle", value: "board", icon: "i-lucide-columns-3" },
    { label: "Kolonne", value: "status", icon: "i-lucide-circle-dot" },
    { label: "Min rækkefølge", value: "order", icon: "i-lucide-grip-vertical" }
];

const isFinished = (card: MyCardDto) => !!card.completedAt || card.placements.every((placement) => placement.isDoneColumn);
const daysUntil = (date: string) => Math.round((Date.parse(date) - Date.parse(today.value)) / 86400000);
const isOverdue = (card: MyCardDto) => !isFinished(card) && !!card.dueDate && daysUntil(card.dueDate) < 0;
const isDueWithinWeek = (card: MyCardDto) => !isFinished(card) && !!card.dueDate && daysUntil(card.dueDate) <= 7;
const isWaiting = (card: MyCardDto) => !isFinished(card) && card.waitingOn.some((dependency) => !dependency.isDone);

const openCards = computed(() => cards.value.filter((card) => !isFinished(card)));
const quickFilters = computed(() => [
    { key: "all" as const, label: "Åbne kort", icon: "i-lucide-list-todo", count: openCards.value.length },
    { key: "overdue" as const, label: "Overskredet", icon: "i-lucide-alarm-clock", count: openCards.value.filter(isOverdue).length },
    { key: "week" as const, label: "Deadline inden 7 dage", icon: "i-lucide-calendar-range", count: openCards.value.filter(isDueWithinWeek).length },
    { key: "waiting" as const, label: "Venter på andre", icon: "i-lucide-link", count: openCards.value.filter(isWaiting).length }
]);

const boardItems = computed(() => {
    const boards = new Map<number, string>();
    for (const card of cards.value) {
        for (const placement of card.placements) boards.set(Number(placement.boardId), placement.boardTitle);
    }

    return [
        { label: "Alle tavler", value: "all" },
        ...[...boards.entries()]
            .sort((first, second) => first[1].localeCompare(second[1], "da-DK"))
            .map(([id, title]) => ({ label: title, value: String(id) }))
    ];
});

const filteredCards = computed(() => {
    const term = search.value.trim().toLocaleLowerCase("da-DK");

    return cards.value.filter((card) => {
        if (boardFilter.value !== "all" && !card.placements.some((placement) => String(placement.boardId) === boardFilter.value)) return false;
        if (quickFilter.value === "overdue" && !isOverdue(card)) return false;
        if (quickFilter.value === "week" && !isDueWithinWeek(card)) return false;
        if (quickFilter.value === "waiting" && !isWaiting(card)) return false;
        if (term && !`ds-${card.id} ${card.title}`.toLocaleLowerCase("da-DK").includes(term)) return false;

        return true;
    });
});

const isFiltering = computed(() => search.value.trim() !== "" || boardFilter.value !== "all" || quickFilter.value !== "all");

function compareByOwnOrder(first: MyCardDto, second: MyCardDto) {
    const firstOrder = first.sortOrder === null ? Number.MAX_SAFE_INTEGER : Number(first.sortOrder);
    const secondOrder = second.sortOrder === null ? Number.MAX_SAFE_INTEGER : Number(second.sortOrder);

    return firstOrder - secondOrder || cards.value.indexOf(first) - cards.value.indexOf(second);
}

const groups = computed(() => {
    const open = filteredCards.value.filter((card) => !isFinished(card));
    const finished = filteredCards.value.filter(isFinished);
    let result: { key: string; label: string; cards: MyCardDto[] }[];

    if (grouping.value === "order") {
        result = [{ key: "order", label: "Min rækkefølge", cards: [...open].sort(compareByOwnOrder) }];
    } else if (grouping.value === "board") {
        result = boardItems.value
            .filter((item) => item.value !== "all")
            .map((item) => ({
                key: `board-${item.value}`,
                label: item.label,
                cards: open.filter((card) => String(card.placements[0]?.boardId) === item.value)
            }));
    } else if (grouping.value === "status") {
        const columnTitles = [...new Set(open.map((card) => card.placements[0]?.columnTitle ?? ""))]
            .sort((first, second) => first.localeCompare(second, "da-DK"));
        result = columnTitles.map((title) => ({
            key: `column-${title}`,
            label: title,
            cards: open.filter((card) => (card.placements[0]?.columnTitle ?? "") === title)
        }));
    } else {
        result = [
            { key: "overdue", label: "Overskredet", cards: open.filter(isOverdue) },
            { key: "soon", label: "I dag og i morgen", cards: open.filter((card) => !!card.dueDate && daysUntil(card.dueDate) >= 0 && daysUntil(card.dueDate) <= 1) },
            { key: "week", label: "Denne uge", cards: open.filter((card) => !!card.dueDate && daysUntil(card.dueDate) > 1 && daysUntil(card.dueDate) <= 7) },
            { key: "later", label: "Senere", cards: open.filter((card) => !!card.dueDate && daysUntil(card.dueDate) > 7) },
            { key: "no-date", label: "Uden deadline", cards: open.filter((card) => !card.dueDate) }
        ];
    }

    if (includeCompleted.value) result.push({ key: "finished", label: "Klarmeldt eller færdig", cards: finished });

    return result.filter((group) => group.cards.length > 0);
});

async function saveOrder(ordered: MyCardDto[]) {
    ordered.forEach((card, index) => { card.sortOrder = index; });
    const ok = await boardService.setMyCardOrder(ordered.map((card) => Number(card.id)));
    if (!ok) {
        notify.error("Rækkefølgen kunne ikke gemmes.");
        await loadCards();
    }
}

async function moveCard(card: MyCardDto, direction: -1 | 1) {
    const ordered = cards.value.filter((item) => !isFinished(item)).sort(compareByOwnOrder);
    const index = ordered.indexOf(card);
    const target = index + direction;
    if (index < 0 || target < 0 || target >= ordered.length) return;

    ordered.splice(index, 1);
    ordered.splice(target, 0, card);
    await saveOrder(ordered);
}

function onDragStart(card: MyCardDto) {
    draggedId.value = Number(card.id);
}

function onDragOver(event: DragEvent, card: MyCardDto) {
    if (draggedId.value === null || grouping.value !== "order") return;

    event.preventDefault();
    const element = event.currentTarget as HTMLElement;
    const bounds = element.getBoundingClientRect();
    dropTarget.value = { id: Number(card.id), position: event.clientY < bounds.top + bounds.height / 2 ? "before" : "after" };
}

async function onDrop(event: DragEvent, groupCards: MyCardDto[]) {
    event.preventDefault();
    const draggedCard = groupCards.find((card) => Number(card.id) === draggedId.value);
    const target = dropTarget.value;
    onDragEnd();
    if (!draggedCard || !target || target.id === Number(draggedCard.id)) return;

    const ordered = groupCards.filter((card) => card !== draggedCard);
    const targetIndex = ordered.findIndex((card) => Number(card.id) === target.id);
    if (targetIndex < 0) return;

    ordered.splice(target.position === "before" ? targetIndex : targetIndex + 1, 0, draggedCard);
    await saveOrder(ordered);
}

function onDragEnd() {
    draggedId.value = null;
    dropTarget.value = null;
}

function toggleGroup(key: string) {
    const next = new Set(collapsed.value);
    if (next.has(key)) next.delete(key);
    else next.add(key);
    collapsed.value = next;
}

async function loadCards() {
    loading.value = true;
    try {
        cards.value = await boardService.getMyCards(includeCompleted.value);
    } finally {
        loading.value = false;
    }
}

async function setCompletion(card: MyCardDto, completed: boolean) {
    const userId = meStore.Me?.id;
    const placement = card.placements[0];
    if (!userId || !placement) return false;

    completingId.value = Number(card.id);
    try {
        await boardService.setCompletion(Number(placement.boardId), Number(card.id), userId, completed);
        return true;
    } catch {
        notify.error("Klarmeldingen kunne ikke gemmes.");
        return false;
    } finally {
        completingId.value = null;
    }
}

async function toggleCompletion(card: MyCardDto) {
    const completed = !card.completedAt;
    if (!await setCompletion(card, completed)) return;

    await loadCards();
    if (!completed) return;

    toast.add({
        title: `DS-${card.id}: din del er klarmeldt`,
        description: "Kortet bliver i sin kolonne.",
        color: "success",
        icon: "i-lucide-circle-check",
        actions: [{
            label: "Fortryd",
            color: "neutral",
            variant: "outline",
            onClick: async () => {
                if (await setCompletion(card, false)) await loadCards();
            }
        }]
    });
}

async function openCard(card: MyCardDto) {
    const placement = card.placements[0];
    if (!placement) return;

    cardBoardId.value = Number(placement.boardId);
    cardColumnId.value = Number(placement.columnId);
    openedCardId.value = Number(card.id);
    await boardStore.GET_BOARD(cardBoardId.value);
    if (!openedCard.value) {
        notify.error("Kortet kunne ikke åbnes.");
        return;
    }

    cardOpen.value = true;
}

function currentDate() {
    return new Intl.DateTimeFormat("sv-SE", { timeZone: "Europe/Copenhagen" }).format(new Date());
}

watch(includeCompleted, () => { void loadCards(); });

watch(cardOpen, (open) => {
    if (!open) void loadCards();
});

onMounted(() => {
    dateRefresh = setInterval(() => { today.value = currentDate(); }, 60000);
    void loadCards();
});

onBeforeUnmount(() => clearInterval(dateRefresh));
</script>
