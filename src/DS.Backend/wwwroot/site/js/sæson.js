const theme = document.documentElement.dataset.tema;
const storageKey = "ds28-stop";
const stoppedClass = "uden-bevægelse";
const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
const rocketColors = ["#F5CF3A", "#F08A2C", "#E8534A", "#E07A8F", "#5BB4E5", "#8CCB6E", "#F3E3C3"];
const fullCircle = Math.PI * 2;

const random = (from, to) => from + Math.random() * (to - from);
const randomColor = () => rocketColors[Math.floor(Math.random() * rocketColors.length)];

let stopped = readStopped();
let lastTime = 0;
let frame = 0;

function readStopped() {
    try {
        return sessionStorage.getItem(storageKey) === "1";
    } catch {
        return false;
    }
}

function saveStopped() {
    try {
        sessionStorage.setItem(storageKey, stopped ? "1" : "0");
    } catch {
        return;
    }
}

function createScene(host) {
    const canvas = document.createElement("canvas");
    canvas.className = "sæson-lærred";
    canvas.setAttribute("aria-hidden", "true");
    host.prepend(canvas);

    return { host, canvas, context: canvas.getContext("2d"), width: 0, height: 0, flakes: [], stars: [], rockets: [], sparks: [], nextRocket: 0, visible: false };
}

function resizeScene(scene) {
    const width = scene.host.clientWidth;
    const height = scene.host.clientHeight;
    if (width === scene.width && height === scene.height) return;

    const density = Math.min(devicePixelRatio || 1, 2);
    scene.width = width;
    scene.height = height;
    scene.canvas.width = width * density;
    scene.canvas.height = height * density;
    scene.context.setTransform(density, 0, 0, density, 0, 0);

    const flakeCount = Math.min(170, Math.round(width * height / 6500));
    scene.flakes = Array.from({ length: flakeCount }, () => ({
        x: random(0, width),
        y: random(0, height),
        radius: random(1.2, 3.8),
        phase: random(0, fullCircle)
    }));

    const hasOwnStars = scene.host.matches(".nat, .aften");
    const starCount = hasOwnStars ? 0 : Math.round(width * height / 14000);
    scene.stars = Array.from({ length: starCount }, () => {
        const depth = Math.random() ** 1.6;
        return { x: random(0, width), y: depth * height * .6, radius: random(.7, 1.8), opacity: .85 - depth * .6, phase: random(0, fullCircle) };
    });
}

function drawDot(context, x, y, radius, opacity) {
    context.globalAlpha = opacity;
    context.beginPath();
    context.arc(x, y, radius, 0, fullCircle);
    context.fill();
}

function drawStars(scene, time) {
    scene.context.fillStyle = "#F3E3C3";
    for (const star of scene.stars) {
        drawDot(scene.context, star.x, star.y, star.radius, star.opacity * (.75 + .25 * Math.sin(time * 1.3 + star.phase)));
    }
    scene.context.globalAlpha = 1;
}

function drawSnow(scene, elapsed, time) {
    scene.context.fillStyle = "#fff";
    for (const flake of scene.flakes) {
        flake.y += (14 + flake.radius * 13) * elapsed;
        flake.x += Math.sin(time * .7 + flake.phase) * 11 * elapsed + 5 * elapsed;
        if (flake.y > scene.height + 5) {
            flake.y = -5;
            flake.x = random(0, scene.width);
        }
        if (flake.x > scene.width + 5) flake.x = -5;
        drawDot(scene.context, flake.x, flake.y, flake.radius, .45 + flake.radius * .13);
    }
    scene.context.globalAlpha = 1;
}

function rocketTarget(scene) {
    const narrow = scene.width < 900;
    const leftSide = Math.random() < .5;

    if (scene.host.matches(".scene")) return [random(narrow ? .5 : .52, .95), random(.18, .5)];

    if (scene.host.matches(".by")) {
        if (narrow) return [random(.05, .95), random(.1, .5)];
        return [leftSide ? random(.05, .27) : random(.73, .95), random(.14, .5)];
    }

    return [leftSide ? random(.05, .3) : random(.7, .95), random(.1, .3)];
}

function launchRocket(scene, x, y) {
    if (scene.rockets.length > 5) return;

    const ground = scene.height * (scene.host.matches(".nat") ? .72 : .82);
    const startX = x + random(-40, 40);
    const startY = Math.max(ground, y + 60);
    scene.rockets.push({ x: startX, y: startY, startX, startY, targetX: x, targetY: y, progress: 0, color: randomColor() });
}

function explode(scene, x, y, color) {
    const sparkCount = 44;
    const coreCount = 14;
    const force = Math.min(270, 110 + scene.width * .11, scene.height * .5) * random(.75, 1.15);
    const shape = Math.random();
    const secondColor = randomColor();

    for (let index = 0; index < sparkCount; index++) {
        const angle = index / sparkCount * fullCircle;
        const alternate = index % 2 === 1;
        let speed = force;
        if (shape >= .7) speed = force * random(.25, 1);
        else if (shape >= .35 && alternate) speed = force * .55;

        scene.sparks.push({
            x,
            y,
            speedX: Math.cos(angle) * speed,
            speedY: Math.sin(angle) * speed,
            age: 0,
            lifetime: random(1.4, 2.1),
            color: shape >= .35 && alternate ? secondColor : color
        });
    }

    for (let index = 0; index < coreCount; index++) {
        const angle = index / coreCount * fullCircle;
        scene.sparks.push({ x, y, speedX: Math.cos(angle) * force * .28, speedY: Math.sin(angle) * force * .28, age: 0, lifetime: 1.2, color: secondColor });
    }
}

function drawLine(context, fromX, fromY, toX, toY) {
    context.beginPath();
    context.moveTo(fromX, fromY);
    context.lineTo(toX, toY);
    context.stroke();
}

function drawRockets(scene, elapsed) {
    scene.context.strokeStyle = "#F5CF3A";
    scene.context.lineWidth = 3;
    scene.rockets = scene.rockets.filter(rocket => {
        const { x: previousX, y: previousY } = rocket;
        rocket.progress = Math.min(1, rocket.progress + elapsed / .95);
        const eased = 1 - (1 - rocket.progress) ** 2;
        rocket.x = rocket.startX + (rocket.targetX - rocket.startX) * eased;
        rocket.y = rocket.startY + (rocket.targetY - rocket.startY) * eased;
        drawLine(scene.context, previousX - (rocket.x - previousX) * 2, previousY - (rocket.y - previousY) * 2, rocket.x, rocket.y);
        if (rocket.progress < 1) return true;

        explode(scene, rocket.targetX, rocket.targetY, rocket.color);
        return false;
    });
}

function drawSparks(scene, elapsed) {
    const drag = Math.exp(-1.7 * elapsed);
    scene.context.lineWidth = 3.2;
    scene.sparks = scene.sparks.filter(spark => {
        spark.age += elapsed;
        spark.speedX *= drag;
        spark.speedY = spark.speedY * drag + 42 * elapsed;
        spark.x += spark.speedX * elapsed;
        spark.y += spark.speedY * elapsed;
        scene.context.globalAlpha = Math.max(0, 1 - (spark.age / spark.lifetime) ** 2);
        scene.context.strokeStyle = spark.color;
        drawLine(scene.context, spark.x - spark.speedX * .13, spark.y - spark.speedY * .13, spark.x, spark.y);
        return spark.age < spark.lifetime;
    });
    scene.context.globalAlpha = 1;
}

function drawFireworks(scene, elapsed, time) {
    scene.context.lineCap = "round";
    drawStars(scene, time);
    if (time > scene.nextRocket) {
        const [x, y] = rocketTarget(scene);
        launchRocket(scene, x * scene.width, y * scene.height);
        scene.nextRocket = time + random(.7, 1.7);
    }
    drawRockets(scene, elapsed);
    drawSparks(scene, elapsed);
}

function clearScene(scene) {
    scene.context.clearRect(0, 0, scene.width, scene.height);
}

function isStill() {
    return stopped || reducedMotion.matches;
}

function drawFrame(now) {
    const time = now / 1000;
    const elapsed = Math.min(.05, time - lastTime);
    frame = 0;
    lastTime = time;

    for (const scene of scenes) {
        if (!scene.visible) continue;

        resizeScene(scene);
        clearScene(scene);
        if (theme === "jul") drawSnow(scene, elapsed, time);
        else drawFireworks(scene, elapsed, time);
    }

    requestFrame();
}

function requestFrame() {
    if (frame || isStill() || !scenes.some(scene => scene.visible)) return;

    frame = requestAnimationFrame(drawFrame);
}

function drawStill() {
    for (const scene of scenes) {
        resizeScene(scene);
        clearScene(scene);
        if (theme === "jul") {
            drawSnow(scene, 0, 0);
            continue;
        }

        scene.rockets = [];
        scene.sparks = [];
        for (let index = 0; index < 3; index++) {
            const [x, y] = rocketTarget(scene);
            explode(scene, x * scene.width, y * scene.height, rocketColors[index * 2]);
        }
        for (let step = 0; step < 14; step++) {
            clearScene(scene);
            drawStars(scene, 0);
            scene.context.lineCap = "round";
            drawSparks(scene, .05);
        }
        scene.sparks = [];
    }
}

function createStopButton() {
    const button = document.createElement("button");
    button.type = "button";
    button.className = "sæson-stop";
    button.addEventListener("click", () => {
        stopped = !stopped;
        saveStopped();
        update();
    });
    document.querySelector(".top > a").after(button);

    return button;
}

function update() {
    const icon = stopped ? "M5,2 L17,10 L5,18 Z" : "M4,3 H8 V17 H4 Z M12,3 H16 V17 H12 Z";
    const label = `${stopped ? "Start" : "Stop"} ${theme === "jul" ? "sneen" : "fyrværkeriet"}`;
    cancelAnimationFrame(frame);
    frame = 0;
    document.documentElement.classList.toggle(stoppedClass, stopped);
    stopButton.innerHTML = `<svg width="20" height="20" viewBox="0 0 20 20" aria-hidden="true"><path fill="currentColor" d="${icon}"/></svg>`;
    stopButton.title = label;
    stopButton.setAttribute("aria-label", label);
    stopButton.hidden = reducedMotion.matches;

    if (isStill()) drawStill();
    else requestFrame();
}

function launchFromClick(scene, event) {
    if (theme !== "nytår" || isStill() || event.target.closest("a, button, summary, details, input, .gørnu")) return;

    const bounds = scene.host.getBoundingClientRect();
    launchRocket(scene, event.clientX - bounds.left, event.clientY - bounds.top);
}

const scenes = [...document.querySelectorAll(".by, .scene, section.nat, .aftenby")].map(createScene);
const stopButton = createStopButton();
const observer = new IntersectionObserver(entries => {
    for (const entry of entries) {
        scenes.find(scene => scene.host === entry.target).visible = entry.isIntersecting;
    }
    requestFrame();
});

for (const scene of scenes) {
    observer.observe(scene.host);
    scene.host.addEventListener("click", event => launchFromClick(scene, event));
}

addEventListener("resize", () => {
    if (isStill()) drawStill();
});
reducedMotion.addEventListener("change", update);
update();
