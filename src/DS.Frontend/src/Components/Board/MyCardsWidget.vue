<template>
    <section class="overflow-hidden rounded-lg border border-default">
        <div class="flex items-center gap-2 border-b border-default px-4 py-3">
            <UIcon name="i-lucide-list-todo" class="size-4 text-primary" />
            <h2 class="text-sm font-semibold text-highlighted">Dine næste kort</h2>
            <UButton to="/board/mine" color="primary" variant="link" size="sm" trailing-icon="i-lucide-arrow-right" :label="openCount > 0 ? `Se alle ${openCount}` : 'Mine kort'" class="ms-auto" />
        </div>

        <div v-if="loading && cards.length === 0" class="flex flex-col gap-2 p-4">
            <USkeleton v-for="index in 3" :key="index" class="h-10" />
        </div>

        <p v-else-if="nextCards.length === 0" class="px-4 py-6 text-center text-sm text-muted">Du har ingen åbne kort.</p>

        <div v-else>
            <MyCardRow
                v-for="card in nextCards"
                :key="card.id"
                :card="card"
                :today="today"
                :busy="completingId === Number(card.id)"
                @open="openCard"
                @toggle-completion="toggleCompletion"
            />
        </div>
    </section>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from "vue";
import { useRouter } from "vue-router";
import type { MyCardDto } from "@/types";
import BoardService from "@/Services/BoardService";
import { currentCopenhagenDate, useMyCardCompletion } from "@/lib/board/myCardCompletion";
import { useMyBoardsLiveUpdates } from "@/lib/board/boardLiveUpdates";
import MyCardRow from "@/Components/Board/MyCardRow.vue";

const maxCards = 5;

const router = useRouter();
const boardService = new BoardService();

const cards = ref<MyCardDto[]>([]);
const loading = ref(false);
const today = ref(currentCopenhagenDate());
let dateRefresh: ReturnType<typeof setInterval> | undefined;

const openCount = computed(() => cards.value.length);
const nextCards = computed(() => cards.value.slice(0, maxCards));

const { completingId, toggleCompletion } = useMyCardCompletion(loadCards);
const liveUpdates = useMyBoardsLiveUpdates(() => { void loadCards(); });

async function loadCards() {
    loading.value = true;
    try {
        cards.value = await boardService.getMyCards(false);
    } finally {
        loading.value = false;
    }
}

async function openCard(card: MyCardDto) {
    const placement = card.placements[0];
    if (!placement) return;

    await router.push(`/board/${placement.boardId}/card/${card.id}`);
}

onMounted(() => {
    dateRefresh = setInterval(() => { today.value = currentCopenhagenDate(); }, 60000);
    void loadCards();
    void liveUpdates.connect();
});

onBeforeUnmount(() => clearInterval(dateRefresh));
</script>
