<template>
    <UDashboardPanel id="site-page-edit">
        <template #header>
            <UDashboardNavbar :title="navbarTitle">
                <template #leading>
                    <UDashboardSidebarCollapse />
                    <UButton :to="{ path: '/site', query: { type: form.type } }" color="neutral" variant="ghost" icon="i-lucide-arrow-left" aria-label="Tilbage til hjemmesiden" />
                </template>
                <template #trailing>
                    <UBadge v-if="page" :label="page.status === 'Published' ? 'Udgivet' : 'Kladde'" :color="page.status === 'Published' ? 'success' : 'neutral'" variant="subtle" />
                    <UBadge v-if="dirty" label="Ikke gemt" color="warning" variant="subtle" />
                </template>
                <template #right>
                    <UButton v-if="page" color="error" variant="ghost" icon="i-lucide-trash-2" aria-label="Slet" :disabled="busy !== ''" @click="deleteOpen = true" />
                    <UButton v-if="page?.status === 'Published'" color="neutral" variant="outline" label="Afpublicér" :loading="busy === 'unpublish'" :disabled="busy !== ''" @click="unpublish" />
                    <UButton color="neutral" variant="outline" label="Gem" :loading="busy === 'save'" :disabled="busy !== '' || (!dirty && !!page)" @click="save" />
                    <UButton :label="page?.status === 'Published' ? 'Gem og udgiv' : 'Udgiv'" icon="i-lucide-send" :loading="busy === 'publish'" :disabled="busy !== '' || (page?.status === 'Published' && !dirty)" @click="publish" />
                </template>
            </UDashboardNavbar>
        </template>

        <template #body>
            <div class="mx-auto flex w-full max-w-6xl flex-col gap-4">
                <UAlert v-if="error" color="error" variant="subtle" icon="i-lucide-circle-alert" :title="error" />

                <template v-if="loading">
                    <USkeleton class="h-12" />
                    <USkeleton class="h-96" />
                </template>

                <template v-else-if="loaded">
                    <UTabs v-model="view" :items="viewTabs" :content="false" class="w-full" />

                    <div v-show="view === 'edit'" class="grid gap-4 lg:grid-cols-[minmax(0,1fr)_20rem]">
                        <div class="flex min-w-0 flex-col gap-4">
                            <UFormField label="Titel" required>
                                <UInput v-model="form.title" size="xl" class="w-full" placeholder="Fx Praktisk info" @update:model-value="onTitleChange" />
                            </UFormField>

                            <UFormField label="Resumé" :description="form.type === 'News' ? 'Vises på opslagstavlen og øverst i nyheden.' : 'Vises med fed øverst på siden.'">
                                <UTextarea :model-value="form.summary ?? ''" :rows="2" autoresize class="w-full" @update:model-value="(value: string) => form.summary = value" />
                            </UFormField>

                            <UFormField label="Brødtekst">
                                <SiteRichTextEditor v-model="form.bodyHtml" />
                            </UFormField>
                        </div>

                        <div class="flex flex-col gap-4">
                            <UCard>
                                <div class="flex flex-col gap-4">
                                    <UFormField label="Type">
                                        <USelect v-model="form.type" :items="typeItems" class="w-full" :disabled="!!page" />
                                    </UFormField>

                                    <UFormField label="Adresse" :error="slugError || undefined" description="a-z, tal og bindestreger. Brug / til undersider.">
                                        <UInput v-model="form.slug" class="w-full font-mono" @update:model-value="slugTouched = true">
                                            <template #leading>
                                                <span class="text-sm text-muted">/</span>
                                            </template>
                                        </UInput>
                                    </UFormField>

                                    <template v-if="form.type === 'Page'">
                                        <USwitch v-model="inMenu" label="Vis i menuen" />
                                        <UFormField v-if="inMenu" label="Placering i menuen" description="Lavest tal står først.">
                                            <UInputNumber v-model="menuOrderValue" :min="0" class="w-full" />
                                        </UFormField>
                                    </template>

                                    <UFormField label="Udgivelsestidspunkt" description="Tomt sættes til tidspunktet for første udgivelse.">
                                        <UInput v-model="publishedAtLocal" type="datetime-local" class="w-full" />
                                    </UFormField>
                                </div>
                            </UCard>

                            <UCard>
                                <div class="flex flex-col gap-3">
                                    <p class="text-sm font-medium text-highlighted">Hovedbillede</p>
                                    <img v-if="form.heroImagePublicId" :src="service.publicImageUrl(form.heroImagePublicId)" alt="" class="aspect-video w-full rounded-md object-cover ring ring-default">
                                    <div class="flex gap-2">
                                        <UButton color="neutral" variant="outline" size="sm" icon="i-lucide-upload" :label="form.heroImagePublicId ? 'Skift billede' : 'Upload billede'" :loading="uploadingHero" @click="heroInput?.click()" />
                                        <UButton v-if="form.heroImagePublicId" color="error" variant="ghost" size="sm" label="Fjern" @click="removeHero" />
                                    </div>
                                    <input ref="heroInput" type="file" accept="image/*" class="hidden" @change="onHeroSelected">
                                </div>
                            </UCard>

                            <UCard>
                                <UFormField label="SEO-beskrivelse" :description="`Vises i søgeresultater. ${form.seoDescription?.length ?? 0}/300 tegn.`">
                                    <UTextarea :model-value="form.seoDescription ?? ''" :rows="3" :maxlength="300" class="w-full" @update:model-value="(value: string) => form.seoDescription = value" />
                                </UFormField>
                            </UCard>
                        </div>
                    </div>

                    <div v-if="view === 'preview'" class="overflow-hidden rounded-md ring ring-default">
                        <iframe :srcdoc="previewHtml" sandbox="allow-same-origin" title="Forhåndsvisning af siden" class="h-[75vh] w-full bg-white" />
                    </div>
                </template>
            </div>

            <ConfirmModal
                v-model:open="deleteOpen"
                :title="`Slet ${form.type === 'News' ? 'nyheden' : 'siden'}?`"
                :description="`»${form.title}« fjernes fra hjemmesiden og fra listen. Adressen kan bruges igen.`"
                confirm-label="Slet"
                color="error"
                :loading="busy === 'delete'"
                @confirm="remove"
            />
        </template>
    </UDashboardPanel>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref, useTemplateRef } from "vue";
import { onBeforeRouteLeave, useRoute, useRouter } from "vue-router";
import type { SelectItem, TabsItem } from "@nuxt/ui";
import SitePageService, { type SitePage, type SitePageInput, type SitePageType } from "@/Services/SitePageService";
import FileService from "@/Services/FileService";
import SiteRichTextEditor from "@/Components/Site/SiteRichTextEditor.vue";
import ConfirmModal from "@/Components/ConfirmModal.vue";
import { getErrorMessage } from "@/lib/api";
import { useNotify } from "@/lib/notify";
import { SLUG_PATTERN, fromDateTimeLocal, slugify, toDateTimeLocal } from "@/lib/site";

interface SitePageForm extends SitePageInput {
    heroImagePublicId: string | null;
}

const service = new SitePageService();
const fileService = new FileService();
const notify = useNotify();
const route = useRoute();
const router = useRouter();

const viewTabs: TabsItem[] = [
    { label: "Rediger", value: "edit", icon: "i-lucide-pencil" },
    { label: "Forhåndsvisning", value: "preview", icon: "i-lucide-eye" }
];

const typeItems: SelectItem[] = [
    { label: "Side", value: "Page" },
    { label: "Nyhed", value: "News" }
];

const heroInput = useTemplateRef<HTMLInputElement>("heroInput");

const page = ref<SitePage | null>(null);
const form = reactive<SitePageForm>(emptyForm(route.query.type === "News" ? "News" : "Page"));
const savedSnapshot = ref("");
const slugTouched = ref(false);
const view = ref("edit");
const loading = ref(true);
const loaded = ref(false);
const busy = ref<"" | "save" | "publish" | "unpublish" | "delete">("");
const uploadingHero = ref(false);
const deleteOpen = ref(false);
const error = ref("");

const isNew = computed(() => route.params.id === "new");
const navbarTitle = computed(() => form.title.trim() || (form.type === "News" ? "Ny nyhed" : "Ny side"));
const dirty = computed(() => snapshot() !== savedSnapshot.value);
const slugError = computed(() => form.slug && !SLUG_PATTERN.test(form.slug.trim().replace(/^\/+|\/+$/g, "")) ? "Adressen må kun indeholde a-z, tal og bindestreger." : "");

const inMenu = computed({
    get: () => form.menuOrder != null,
    set: (value: boolean) => { form.menuOrder = value ? 1 : null; }
});

const menuOrderValue = computed({
    get: () => form.menuOrder ?? 0,
    set: (value: number | null) => { form.menuOrder = value ?? 0; }
});

const publishedAtLocal = computed({
    get: () => toDateTimeLocal(form.publishedAt),
    set: (value: string) => { form.publishedAt = fromDateTimeLocal(value); }
});

const previewHtml = computed(() => {
    const title = escapeHtml(form.title || "Uden titel");
    const summary = form.summary?.trim() ? `<p>${escapeHtml(form.summary.trim())}</p>` : "";
    const hero = form.heroImagePublicId ? `<img src="${service.publicImageUrl(form.heroImagePublicId)}" alt="">` : "";
    const styles = ["gade", "indhold"].map((name) => `<link rel="stylesheet" href="${window.location.origin}/site/css/${name}.css">`).join("");

    return `<!DOCTYPE html><html lang="da"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width">${styles}</head><body>`
        + `<main><section class="scene landskab"><div class="indre" style="padding-top: 32px"><div class="tekst"><h1>${title}</h1>${summary}</div></div></section>`
        + `<section class="felt"><div class="bredde politik uden-indeks"><article class="brødtekst">${hero}${form.bodyHtml}</article></div></section></main></body></html>`;
});

function emptyForm(type: SitePageType): SitePageForm {
    return {
        slug: "",
        type,
        title: "",
        summary: null,
        bodyHtml: "",
        heroImageFileId: null,
        heroImagePublicId: null,
        publishedAt: null,
        menuOrder: null,
        seoDescription: null
    };
}

function escapeHtml(value: string): string {
    return value.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;");
}

function snapshot(): string {
    return JSON.stringify(form);
}

function applyPage(value: SitePage) {
    page.value = value;
    Object.assign(form, {
        slug: value.slug,
        type: value.type,
        title: value.title,
        summary: value.summary,
        bodyHtml: value.bodyHtml,
        heroImageFileId: value.heroImageFileId,
        heroImagePublicId: value.heroImagePublicId,
        publishedAt: value.publishedAt,
        menuOrder: value.menuOrder,
        seoDescription: value.seoDescription
    });
    savedSnapshot.value = snapshot();
    slugTouched.value = true;
}

function onTitleChange(value: string) {
    if (!slugTouched.value) form.slug = slugify(value);
}

function toInput(): SitePageInput {
    return {
        slug: form.slug.trim(),
        type: form.type,
        title: form.title.trim(),
        summary: form.summary?.trim() || null,
        bodyHtml: form.bodyHtml,
        heroImageFileId: form.heroImageFileId,
        publishedAt: form.publishedAt,
        menuOrder: form.menuOrder,
        seoDescription: form.seoDescription?.trim() || null
    };
}

async function persist(): Promise<SitePage | null> {
    error.value = "";
    if (!form.title.trim()) {
        error.value = "Angiv en titel.";
        return null;
    }
    if (slugError.value || !form.slug.trim()) {
        error.value = slugError.value || "Angiv en adresse.";
        return null;
    }

    try {
        const saved = page.value ? await service.update(page.value.id, toInput()) : await service.create(toInput());
        const wasNew = !page.value;
        applyPage(saved);
        if (wasNew) await router.replace({ path: `/site/${saved.id}` });

        return saved;
    } catch (e) {
        error.value = getErrorMessage(e, "Siden kunne ikke gemmes.");
        return null;
    }
}

async function save() {
    busy.value = "save";
    const saved = await persist();
    busy.value = "";
    if (saved) notify.success("Gemt.");
}

async function publish() {
    busy.value = "publish";
    try {
        const saved = dirty.value || !page.value ? await persist() : page.value;
        if (!saved) return;

        applyPage(await service.publish(saved.id));
        notify.success(form.type === "News" ? "Nyheden er udgivet." : "Siden er udgivet.");
    } catch (e) {
        error.value = getErrorMessage(e, "Siden kunne ikke udgives.");
    } finally {
        busy.value = "";
    }
}

async function unpublish() {
    if (!page.value) return;

    busy.value = "unpublish";
    try {
        const updated = await service.unpublish(page.value.id);
        page.value = { ...page.value, status: updated.status };
        notify.success("Siden er ikke længere udgivet.");
    } catch (e) {
        error.value = getErrorMessage(e, "Siden kunne ikke afpubliceres.");
    } finally {
        busy.value = "";
    }
}

async function remove() {
    if (!page.value) return;

    busy.value = "delete";
    try {
        await service.remove(page.value.id);
        savedSnapshot.value = snapshot();
        deleteOpen.value = false;
        notify.success("Slettet.");
        await router.push({ path: "/site", query: { type: form.type } });
    } catch (e) {
        error.value = getErrorMessage(e, "Siden kunne ikke slettes.");
    } finally {
        busy.value = "";
    }
}

async function onHeroSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = "";
    if (!file) return;

    uploadingHero.value = true;
    try {
        const stored = await service.uploadImage(file);
        await fileService.waitUntilReady(stored.publicId);
        form.heroImageFileId = stored.id;
        form.heroImagePublicId = stored.publicId;
    } catch (e) {
        notify.error(getErrorMessage(e, "Billedet kunne ikke uploades."));
    } finally {
        uploadingHero.value = false;
    }
}

function removeHero() {
    form.heroImageFileId = null;
    form.heroImagePublicId = null;
}

async function load() {
    loading.value = true;
    error.value = "";
    try {
        if (isNew.value) {
            savedSnapshot.value = snapshot();
        } else {
            applyPage(await service.get(Number(route.params.id)));
        }
        loaded.value = true;
    } catch (e) {
        error.value = getErrorMessage(e, "Siden kunne ikke hentes.");
    } finally {
        loading.value = false;
    }
}

onBeforeRouteLeave(() => {
    if (!dirty.value) return true;

    return window.confirm("Du har ændringer, der ikke er gemt. Vil du forlade siden?");
});

onMounted(load);
</script>
