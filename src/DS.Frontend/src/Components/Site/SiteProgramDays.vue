<template>
    <div class="flex flex-col gap-4">
        <p class="text-sm text-muted">
            Programmet vises på hjemmesiden under Program med én fane pr. udgivet dag. Dagene kommer fra lejrindstillingerne.
        </p>

        <UAlert v-if="error" color="error" variant="subtle" icon="i-lucide-circle-alert" :title="error" :actions="[{ label: 'Prøv igen', color: 'error', variant: 'outline', onClick: load }]" />

        <UCard :ui="{ body: 'p-0 sm:p-0' }">
            <div v-if="loading" class="flex flex-col gap-3 p-4 sm:p-6">
                <USkeleton v-for="index in 7" :key="index" class="h-10" />
            </div>

            <p v-else-if="days.length === 0" class="py-6 text-center text-muted">Der er endnu ingen lejrdage. De oprettes i lejrindstillingerne.</p>

            <ul v-else class="divide-y divide-default">
                <li v-for="day in days" :key="day.campDayId">
                    <button type="button" class="flex w-full items-center gap-3 px-4 py-3 text-left hover:bg-elevated/50" @click="openEdit(day)">
                        <span class="min-w-0 flex-1">
                            <span class="block font-medium text-highlighted first-letter:uppercase">{{ formatLongDay(day.date) }}</span>
                            <span class="block truncate text-sm text-muted">{{ day.title || "Ingen overskrift" }}</span>
                        </span>
                        <span class="text-sm text-muted">{{ day.items.length === 1 ? "1 punkt" : `${day.items.length} punkter` }}</span>
                        <UBadge :label="day.isPublished ? 'Udgivet' : 'Kladde'" :color="day.isPublished ? 'success' : 'neutral'" variant="subtle" />
                    </button>
                </li>
            </ul>
        </UCard>

        <UModal v-model:open="editOpen" :title="editing ? `Program for ${formatLongDay(editing.date)}` : 'Program'" :dismissible="false" :ui="{ content: 'sm:max-w-3xl' }">
            <template #body>
                <form id="site-program-form" class="flex flex-col gap-4" @submit.prevent="save">
                    <UFormField label="Overskrift">
                        <UInput v-model="form.title" placeholder="Fx Ankomst" maxlength="100" class="w-full" />
                    </UFormField>
                    <UFormField label="Beskrivelse">
                        <UInput v-model="form.description" placeholder="Én sætning om dagen" maxlength="300" class="w-full" />
                    </UFormField>

                    <div class="flex flex-col gap-3">
                        <h3 class="font-medium text-highlighted">Punkter</h3>
                        <p v-if="form.items.length === 0" class="text-sm text-muted">Dagen har endnu ingen punkter.</p>
                        <div v-for="(item, index) in form.items" :key="item.key" class="flex flex-col gap-3 rounded-md border border-default p-3">
                            <div class="flex flex-wrap items-end gap-3">
                                <UFormField label="Kl." required>
                                    <UInput v-model="item.startTime" type="time" required />
                                </UFormField>
                                <UFormField label="Titel" required class="min-w-48 flex-1">
                                    <UInput v-model="item.title" maxlength="120" required class="w-full" />
                                </UFormField>
                                <UFormField label="Ikon">
                                    <USelect v-model="item.icon" :items="iconItems" class="w-40" />
                                </UFormField>
                                <UButton icon="i-lucide-trash-2" color="error" variant="ghost" :aria-label="`Fjern ${item.title || 'punktet'}`" @click="form.items.splice(index, 1)" />
                            </div>
                            <UFormField label="Beskrivelse">
                                <UInput v-model="item.description" maxlength="500" class="w-full" />
                            </UFormField>
                            <USwitch v-model="item.isLeadersOnly" label="Kun for ledere" />
                        </div>
                        <UButton icon="i-lucide-plus" color="neutral" variant="outline" label="Tilføj punkt" class="self-start" @click="addItem" />
                        <p class="text-sm text-muted">Punkterne sorteres efter tidspunkt, når du gemmer. Tidspunkter før kl. 5 hører til natten efter dagen.</p>
                    </div>

                    <USwitch v-model="form.isPublished" label="Udgivet" description="Kun udgivne dage vises på hjemmesiden." />
                </form>
            </template>
            <template #footer>
                <div class="flex w-full justify-end gap-2">
                    <UButton color="neutral" variant="outline" label="Annuller" @click="editOpen = false" />
                    <UButton type="submit" form="site-program-form" label="Gem" :loading="saving" />
                </div>
            </template>
        </UModal>
    </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from "vue";
import SiteProgramService, { type SiteProgramDay, type SiteProgramItem } from "@/Services/SiteProgramService";
import { formatLongDay } from "@/lib/campDays";
import { getErrorMessage } from "@/lib/api";
import { useNotify } from "@/lib/notify";

type FormItem = Omit<SiteProgramItem, "icon"> & { key: number; icon: string };

const NO_ICON = "ingen";

const iconItems = [
    { label: "Intet ikon", value: NO_ICON },
    { label: "Aktiviteter", value: "aktiviteter" },
    { label: "Besked", value: "besked" },
    { label: "Bus", value: "bus" },
    { label: "Grej", value: "grej" },
    { label: "Kort", value: "kort" },
    { label: "Leder", value: "leder" },
    { label: "Lejrbål", value: "lejrbål" },
    { label: "Mad", value: "mad" },
    { label: "Overnatning", value: "overnatning" },
    { label: "Patrulje", value: "patrulje" },
    { label: "Transport", value: "transport" }
];

const service = new SiteProgramService();
const notify = useNotify();

const days = ref<SiteProgramDay[]>([]);
const loading = ref(true);
const error = ref("");
const editOpen = ref(false);
const editing = ref<SiteProgramDay | null>(null);
const saving = ref(false);
const form = reactive({ title: "", description: "", isPublished: false, items: [] as FormItem[] });
let nextKey = 0;

async function load() {
    loading.value = true;
    error.value = "";
    try {
        days.value = await service.list();
    } catch (e) {
        error.value = getErrorMessage(e, "Programmet kunne ikke hentes. Prøv igen.");
    } finally {
        loading.value = false;
    }
}

function openEdit(day: SiteProgramDay) {
    editing.value = day;
    Object.assign(form, {
        title: day.title,
        description: day.description,
        isPublished: day.isPublished,
        items: day.items.map((item) => ({ ...item, icon: item.icon ?? NO_ICON, key: nextKey++ }))
    });
    editOpen.value = true;
}

function addItem() {
    form.items.push({ key: nextKey++, startTime: "", title: "", description: "", icon: NO_ICON, isLeadersOnly: false });
}

async function save() {
    if (!editing.value) return;

    saving.value = true;
    try {
        const saved = await service.save(editing.value.campDayId, {
            title: form.title,
            description: form.description,
            isPublished: form.isPublished,
            items: form.items.map(({ startTime, title, description, icon, isLeadersOnly }) => ({
                startTime,
                title,
                description,
                icon: icon === NO_ICON ? null : icon,
                isLeadersOnly
            }))
        });
        days.value = days.value.map((day) => day.campDayId === saved.campDayId ? saved : day);
        editOpen.value = false;
        notify.success("Gemt.");
    } catch (e) {
        notify.error(getErrorMessage(e, "Dagens program kunne ikke gemmes."));
    } finally {
        saving.value = false;
    }
}

onMounted(load);
</script>
