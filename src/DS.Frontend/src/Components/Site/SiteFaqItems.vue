<template>
    <div class="flex flex-col gap-4">
        <p class="text-sm text-muted">
            Spørgsmålene vises på hjemmesiden under HQ FAQ i den rækkefølge, de står her. Teksten over spørgsmålene skrives på en side med adressen <span class="font-mono">/hq-faq</span>.
        </p>

        <UAlert v-if="error" color="error" variant="subtle" icon="i-lucide-circle-alert" :title="error" :actions="[{ label: 'Prøv igen', color: 'error', variant: 'outline', onClick: load }]" />

        <UCard :ui="{ body: 'p-0 sm:p-0' }">
            <div v-if="loading" class="flex flex-col gap-3 p-4 sm:p-6">
                <USkeleton v-for="index in 4" :key="index" class="h-10" />
            </div>

            <p v-else-if="items.length === 0" class="py-6 text-center text-muted">Der er endnu ingen spørgsmål.</p>

            <ul v-else class="divide-y divide-default">
                <li v-for="(item, index) in items" :key="item.id" class="flex items-center gap-3 px-4 py-3">
                    <div class="flex flex-col">
                        <UButton icon="i-lucide-chevron-up" color="neutral" variant="ghost" size="xs" :aria-label="`Flyt »${item.question}« op`" :disabled="index === 0 || ordering" @click="move(index, -1)" />
                        <UButton icon="i-lucide-chevron-down" color="neutral" variant="ghost" size="xs" :aria-label="`Flyt »${item.question}« ned`" :disabled="index === items.length - 1 || ordering" @click="move(index, 1)" />
                    </div>
                    <button type="button" class="min-w-0 flex-1 text-left font-medium text-highlighted hover:underline" @click="openEdit(item)">
                        {{ item.question }}
                    </button>
                    <UBadge :label="item.isPublished ? 'Udgivet' : 'Kladde'" :color="item.isPublished ? 'success' : 'neutral'" variant="subtle" />
                    <span class="hidden w-36 text-right text-sm text-muted sm:block">{{ formatSiteDateTime(item.updatedAt) }}</span>
                </li>
            </ul>
        </UCard>

        <UModal v-model:open="editOpen" :title="editing ? 'Rediger spørgsmål' : 'Nyt spørgsmål'" :ui="{ content: 'sm:max-w-3xl' }">
            <template #body>
                <form id="site-faq-form" class="flex flex-col gap-4" @submit.prevent="save">
                    <UFormField label="Spørgsmål" required>
                        <UInput v-model="form.question" placeholder="Fx Har du glemt din kode?" maxlength="300" class="w-full" autofocus />
                    </UFormField>
                    <UFormField label="Svar">
                        <SiteRichTextEditor v-model="form.answerHtml" placeholder="Skriv svaret …" />
                    </UFormField>
                    <USwitch v-model="form.isPublished" label="Udgivet" description="Kun udgivne spørgsmål vises på hjemmesiden." />
                </form>
            </template>
            <template #footer>
                <div class="flex w-full justify-between gap-2">
                    <UButton v-if="editing" color="error" variant="ghost" label="Slet" @click="deleteOpen = true" />
                    <span v-else />
                    <div class="flex gap-2">
                        <UButton color="neutral" variant="outline" label="Annuller" @click="editOpen = false" />
                        <UButton type="submit" form="site-faq-form" label="Gem" :loading="saving" :disabled="!form.question.trim()" />
                    </div>
                </div>
            </template>
        </UModal>

        <ConfirmModal
            v-model:open="deleteOpen"
            title="Slet spørgsmålet?"
            :description="`»${form.question}« fjernes fra hjemmesiden og kan ikke hentes tilbage.`"
            confirm-label="Slet"
            color="error"
            :loading="deleting"
            @confirm="remove"
        />
    </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from "vue";
import SiteFaqService, { type SiteFaqItem } from "@/Services/SiteFaqService";
import SiteRichTextEditor from "@/Components/Site/SiteRichTextEditor.vue";
import ConfirmModal from "@/Components/ConfirmModal.vue";
import { getErrorMessage } from "@/lib/api";
import { useNotify } from "@/lib/notify";
import { formatSiteDateTime } from "@/lib/site";

const service = new SiteFaqService();
const notify = useNotify();

const items = ref<SiteFaqItem[]>([]);
const loading = ref(true);
const error = ref("");
const ordering = ref(false);

const editOpen = ref(false);
const deleteOpen = ref(false);
const editing = ref<SiteFaqItem | null>(null);
const saving = ref(false);
const deleting = ref(false);
const form = reactive({ question: "", answerHtml: "", isPublished: false });

async function load() {
    loading.value = true;
    error.value = "";
    try {
        items.value = await service.list();
    } catch (e) {
        error.value = getErrorMessage(e, "Spørgsmålene kunne ikke hentes. Prøv igen.");
    } finally {
        loading.value = false;
    }
}

function openCreate() {
    editing.value = null;
    Object.assign(form, { question: "", answerHtml: "", isPublished: false });
    editOpen.value = true;
}

function openEdit(item: SiteFaqItem) {
    editing.value = item;
    Object.assign(form, { question: item.question, answerHtml: item.answerHtml, isPublished: item.isPublished });
    editOpen.value = true;
}

async function save() {
    saving.value = true;
    try {
        const input = { question: form.question.trim(), answerHtml: form.answerHtml, isPublished: form.isPublished };
        if (editing.value) {
            const saved = await service.update(editing.value.id, input);
            items.value = items.value.map((item) => item.id === saved.id ? saved : item);
        } else {
            items.value = [...items.value, await service.create(input)];
        }
        editOpen.value = false;
        notify.success("Gemt.");
    } catch (e) {
        notify.error(getErrorMessage(e, "Spørgsmålet kunne ikke gemmes."));
    } finally {
        saving.value = false;
    }
}

async function remove() {
    if (!editing.value) return;

    deleting.value = true;
    try {
        await service.remove(editing.value.id);
        items.value = items.value.filter((item) => item.id !== editing.value?.id);
        deleteOpen.value = false;
        editOpen.value = false;
        notify.success("Slettet.");
    } catch (e) {
        notify.error(getErrorMessage(e, "Spørgsmålet kunne ikke slettes."));
    } finally {
        deleting.value = false;
    }
}

async function move(index: number, direction: -1 | 1) {
    const reordered = [...items.value];
    const [moved] = reordered.splice(index, 1);
    reordered.splice(index + direction, 0, moved);

    ordering.value = true;
    try {
        items.value = await service.setOrder(reordered.map((item) => item.id));
    } catch (e) {
        notify.error(getErrorMessage(e, "Rækkefølgen kunne ikke gemmes."));
        await load();
    } finally {
        ordering.value = false;
    }
}

defineExpose({ openCreate });

onMounted(load);
</script>
