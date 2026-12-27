<template>
    <UModal v-model:open="open" :title="order ? `Ret bestilling ${order.id}` : 'Ny materialebestilling'" :description="description">
        <template #body>
            <form id="material-order-form" class="flex flex-col gap-4" @submit.prevent="save">
                <template v-if="!order">
                    <UFormField label="Aktivitet" required>
                        <USelectMenu v-model="activityId" value-key="value" :items="activityItems" placeholder="Vælg aktivitet" class="w-full" />
                    </UFormField>
                    <UFormField label="Vare fra kataloget" required>
                        <USelectMenu v-model="materialId" value-key="value" :items="materialItems" placeholder="Vælg vare" class="w-full" />
                    </UFormField>
                </template>
                <UFormField :label="unit ? `Antal (${unit})` : 'Antal'" required>
                    <UInputNumber v-model="quantity" :min="1" :max="100000" class="w-full" />
                </UFormField>
                <UFormField label="Budgetpost" :required="order?.state === 'Placed'" help="Skal vælges, før bestillingen kan afgives.">
                    <USelectMenu v-model="financeEntryId" value-key="value" :items="entryItems" placeholder="Vælg budgetpost" class="w-full" />
                </UFormField>

                <dl class="space-y-1.5 rounded-md bg-elevated/50 p-3 text-sm">
                    <div class="flex justify-between gap-3">
                        <dt class="text-muted">Bestillingens beløb</dt>
                        <dd class="font-medium tabular-nums">{{ amount === null ? "Ukendt" : formatDkk(amount) }}</dd>
                    </div>
                    <div class="flex justify-between gap-3">
                        <dt class="text-muted">Disponibelt nu</dt>
                        <dd class="font-medium tabular-nums">{{ availableLabel(available) }}</dd>
                    </div>
                    <div class="flex justify-between gap-3">
                        <dt class="text-muted">{{ order?.state === "Placed" ? "Disponibelt efter ændringen" : "Disponibelt, når den er afgivet" }}</dt>
                        <dd class="font-medium tabular-nums" :class="{ 'text-error': availableAfter !== null && availableAfter < 0 }">{{ availableLabel(availableAfter) }}</dd>
                    </div>
                </dl>
                <UAlert
                    v-if="availableAfter !== null && availableAfter < 0"
                    color="warning"
                    variant="subtle"
                    icon="i-lucide-triangle-alert"
                    title="Bestillingen overskrider budgetposten"
                    description="Den kan stadig gemmes og afgives."
                />
            </form>
        </template>
        <template #footer>
            <div class="flex w-full justify-end gap-2">
                <UButton color="neutral" variant="outline" label="Annuller" @click="open = false" />
                <UButton type="submit" form="material-order-form" :label="order ? 'Gem ændringer' : 'Gem kladde'" :loading="saving" :disabled="!isValid" />
            </div>
        </template>
    </UModal>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import MaterialOrderService, { type MaterialOrder, type MaterialOrderOptions } from "@/Services/MaterialOrderService";
import { getErrorMessage } from "@/lib/api";
import { formatDkk } from "@/lib/currency";
import { useNotify } from "@/lib/notify";

const props = defineProps<{
    order: MaterialOrder | null;
    options: MaterialOrderOptions;
}>();
const open = defineModel<boolean>("open", { required: true });
const emit = defineEmits<{ (e: "saved"): void }>();

const service = new MaterialOrderService();
const notify = useNotify();
const activityId = ref<number | undefined>();
const materialId = ref<number | undefined>();
const quantity = ref(1);
const financeEntryId = ref<number | undefined>();
const saving = ref(false);

const activityItems = computed(() => props.options.activities.map(activity => ({ label: activity.name, value: activity.id })));
const materialItems = computed(() => props.options.materials.map(material => ({
    label: `${material.name} (${formatDkk(material.priceDkk)} pr. ${material.unit})`,
    value: material.id
})));
const entryItems = computed(() => props.options.entries.map(entry => ({ label: entry.name, value: entry.id })));

const description = computed(() => props.order?.state === "Placed"
    ? "Ændringen justerer reservationen på budgetposten."
    : "En kladde påvirker ikke budgettet. Beløbet reserveres først, når bestillingen afgives.");
const material = computed(() => props.options.materials.find(item => item.id === materialId.value));
const unit = computed(() => props.order ? props.order.unit : material.value?.unit);
const unitPrice = computed(() => props.order ? props.order.unitPriceDkk : material.value?.priceDkk ?? null);
const amount = computed(() => unitPrice.value === null ? null : unitPrice.value * (quantity.value || 0));
const available = computed(() => props.options.entries.find(entry => entry.id === financeEntryId.value)?.availableDkk ?? null);
const availableAfter = computed(() => {
    if (available.value === null || amount.value === null) return null;

    const alreadyReserved = props.order?.financeEntryId === financeEntryId.value ? props.order?.reservedDkk ?? 0 : 0;

    return available.value + alreadyReserved - amount.value;
});
const isValid = computed(() => {
    if (!quantity.value || quantity.value < 1) return false;
    if (props.order) return props.order.state !== "Placed" || financeEntryId.value !== undefined;

    return activityId.value !== undefined && materialId.value !== undefined;
});

function availableLabel(value: number | null): string {
    if (financeEntryId.value === undefined) return "Vælg budgetpost";

    return value === null ? "Ukendt" : formatDkk(value);
}

async function save() {
    if (!isValid.value || saving.value) return;

    saving.value = true;
    try {
        const data = { quantity: quantity.value, financeEntryId: financeEntryId.value ?? null };
        if (props.order) {
            await service.update(props.order.id, data);
        } else {
            await service.create({ ...data, activityId: activityId.value!, materialId: materialId.value! });
        }
        notify.success(props.order ? "Bestillingen er rettet." : "Kladden er gemt.");
        open.value = false;
        emit("saved");
    } catch (e) {
        notify.error(getErrorMessage(e, "Bestillingen kunne ikke gemmes."));
    } finally {
        saving.value = false;
    }
}

watch(open, isOpen => {
    if (!isOpen) return;

    activityId.value = undefined;
    materialId.value = undefined;
    quantity.value = props.order?.quantity ?? 1;
    financeEntryId.value = props.order?.financeEntryId ?? undefined;
}, { immediate: true });
</script>
