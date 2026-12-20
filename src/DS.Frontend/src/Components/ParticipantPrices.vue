<template>
    <UCard>
        <template #header>
            <h2 class="font-semibold text-highlighted">Deltagerpriser</h2>
            <p class="text-sm text-muted">Vises på hjemmesidens side om priser og bruges i prisberegneren. Tomme felter vises som "ikke fastsat".</p>
        </template>

        <div v-if="loading" class="flex flex-col gap-3">
            <USkeleton v-for="index in 3" :key="index" class="h-10" />
        </div>

        <form v-else class="flex flex-col gap-4" @submit.prevent="save">
            <UAlert v-if="error" color="error" variant="subtle" icon="i-lucide-circle-alert" :title="error" />

            <div class="grid gap-4 sm:grid-cols-3">
                <UFormField v-for="field in fields" :key="field.key" :label="field.label" :description="field.description">
                    <UInputNumber
                        :model-value="prices[field.key] ?? undefined"
                        :min="0"
                        :max="100000"
                        :format-options="{ style: 'currency', currency: 'DKK', maximumFractionDigits: 0 }"
                        placeholder="Ikke fastsat"
                        :disabled="!canEdit"
                        class="w-full"
                        @update:model-value="(value: number | null) => prices[field.key] = value ?? null"
                    />
                </UFormField>
            </div>

            <div v-if="canEdit" class="flex justify-end gap-2">
                <UButton color="neutral" variant="ghost" label="Ryd alle" :disabled="saving" @click="clearAll" />
                <UButton type="submit" label="Gem priser" :loading="saving" />
            </div>
        </form>
    </UCard>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from "vue";
import ParticipantPriceService, { type ParticipantPrices } from "@/Services/ParticipantPriceService";
import { getErrorMessage } from "@/lib/api";
import { useNotify } from "@/lib/notify";

defineProps<{ canEdit: boolean }>();
const emit = defineEmits<{ saved: [] }>();

const service = new ParticipantPriceService();
const notify = useNotify();

const fields: { key: keyof ParticipantPrices; label: string; description: string }[] = [
    { key: "fullWeek", label: "Hel uge", description: "Pr. deltager" },
    { key: "halfWeek", label: "Halv uge", description: "Pr. deltager" },
    { key: "day", label: "Enkelt dag", description: "Pr. deltager pr. dag" }
];

const prices = reactive<ParticipantPrices>({ fullWeek: null, halfWeek: null, day: null });
const loading = ref(true);
const saving = ref(false);
const error = ref("");

async function load() {
    loading.value = true;
    error.value = "";
    try {
        Object.assign(prices, await service.get());
    } catch (e) {
        error.value = getErrorMessage(e, "Priserne kunne ikke hentes.");
    } finally {
        loading.value = false;
    }
}

function clearAll() {
    prices.fullWeek = null;
    prices.halfWeek = null;
    prices.day = null;
}

async function save() {
    saving.value = true;
    error.value = "";
    try {
        Object.assign(prices, await service.update({ ...prices }));
        notify.success("Priserne er gemt.");
        emit("saved");
    } catch (e) {
        error.value = getErrorMessage(e, "Priserne kunne ikke gemmes.");
    } finally {
        saving.value = false;
    }
}

onMounted(load);
</script>
