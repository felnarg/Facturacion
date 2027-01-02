import assert from "node:assert/strict";
import test from "node:test";
import {
  createAltTapState,
  isMenuActivateKey,
  isStandaloneAltKeyDown,
  nextMenuIndex,
  reduceAltTap,
  shouldHandleGlobalShortcut,
  wrapIndex,
} from "../src/lib/keyboardNav.ts";

const altDown = {
  type: "keydown" as const,
  key: "Alt",
  altKey: true,
  ctrlKey: false,
  metaKey: false,
  shiftKey: false,
};

const altUp = {
  type: "keyup" as const,
  key: "Alt",
  altKey: false,
  ctrlKey: false,
  metaKey: false,
  shiftKey: false,
};

test("Alt aislado se reconoce solo cuando no hay otras teclas modificadoras", () => {
  assert.equal(isStandaloneAltKeyDown(altDown), true);
  assert.equal(
    isStandaloneAltKeyDown({ ...altDown, shiftKey: true }),
    false
  );
  assert.equal(
    isStandaloneAltKeyDown({ ...altDown, ctrlKey: true }),
    false
  );
});

test("un toque de Alt abre o cierra el menú al soltar la tecla", () => {
  const afterDown = reduceAltTap(createAltTapState(), altDown);
  const afterUp = reduceAltTap(afterDown.state, altUp);

  assert.equal(afterDown.toggleMenu, false);
  assert.equal(afterUp.toggleMenu, true);
});

test("Alt+Enter no dispara el menú hamburguesa de un toque de Alt", () => {
  const afterAlt = reduceAltTap(createAltTapState(), altDown);
  const afterEnter = reduceAltTap(afterAlt.state, {
    type: "keydown",
    key: "Enter",
    altKey: true,
    ctrlKey: false,
    metaKey: false,
    shiftKey: false,
  });
  const afterAltUp = reduceAltTap(afterEnter.state, altUp);

  assert.equal(afterEnter.toggleMenu, false);
  assert.equal(afterEnter.state.chorded, true);
  assert.equal(afterAltUp.toggleMenu, false);
});

test("Alt+Enter con stopPropagation igual marca el acorde y no abre el menú", () => {
  const state = createAltTapState();
  const afterAlt = reduceAltTap(state, altDown);
  const enterEvent = {
    type: "keydown" as const,
    key: "Enter",
    altKey: true,
    ctrlKey: false,
    metaKey: false,
    shiftKey: false,
    stopPropagation() {
      this.stopped = true;
    },
    stopped: false,
  };
  enterEvent.stopPropagation();
  const afterEnter = reduceAltTap(afterAlt.state, enterEvent);
  const afterAltUp = reduceAltTap(afterEnter.state, altUp);

  assert.equal(enterEvent.stopped, true);
  assert.equal(afterEnter.state.chorded, true);
  assert.equal(afterAltUp.toggleMenu, false);
});

test("Alt+V con stopPropagation igual marca el acorde y no abre el menú", () => {
  const afterAlt = reduceAltTap(createAltTapState(), altDown);
  const vEvent = {
    type: "keydown" as const,
    key: "v",
    altKey: true,
    ctrlKey: false,
    metaKey: false,
    shiftKey: false,
    stopPropagation() {
      this.stopped = true;
    },
    stopped: false,
  };
  vEvent.stopPropagation();
  const afterV = reduceAltTap(afterAlt.state, vEvent);
  const afterAltUp = reduceAltTap(afterV.state, altUp);

  assert.equal(vEvent.stopped, true);
  assert.equal(afterV.state.chorded, true);
  assert.equal(afterAltUp.toggleMenu, false);
});

test("Alt+V no dispara el menú hamburguesa de un toque de Alt", () => {
  const afterAlt = reduceAltTap(createAltTapState(), altDown);
  const afterV = reduceAltTap(afterAlt.state, {
    type: "keydown",
    key: "v",
    altKey: true,
    ctrlKey: false,
    metaKey: false,
    shiftKey: false,
  });
  const afterAltUp = reduceAltTap(afterV.state, altUp);

  assert.equal(afterV.toggleMenu, false);
  assert.equal(afterV.state.chorded, true);
  assert.equal(afterAltUp.toggleMenu, false);
});

test("Alt+Tab o Alt+flecha no disparan el menú hamburguesa", () => {
  const afterAlt = reduceAltTap(createAltTapState(), altDown);
  const afterTab = reduceAltTap(afterAlt.state, {
    type: "keydown",
    key: "Tab",
    altKey: true,
    ctrlKey: false,
    metaKey: false,
    shiftKey: false,
  });
  const afterAltUp = reduceAltTap(afterTab.state, altUp);

  assert.equal(afterTab.toggleMenu, false);
  assert.equal(afterAltUp.toggleMenu, false);

  const afterAltAgain = reduceAltTap(createAltTapState(), altDown);
  const afterArrow = reduceAltTap(afterAltAgain.state, {
    type: "keydown",
    key: "ArrowLeft",
    altKey: true,
    ctrlKey: false,
    metaKey: false,
    shiftKey: false,
  });
  const afterRelease = reduceAltTap(afterArrow.state, altUp);
  assert.equal(afterRelease.toggleMenu, false);
});

test("ArrowDown y ArrowUp recorren el menú con wrap-around", () => {
  assert.equal(nextMenuIndex(0, "ArrowDown", 4), 1);
  assert.equal(nextMenuIndex(3, "ArrowDown", 4), 0);
  assert.equal(nextMenuIndex(0, "ArrowUp", 4), 3);
  assert.equal(nextMenuIndex(2, "ArrowUp", 4), 1);
  assert.equal(wrapIndex(3, 1, 4), 0);
});

test("Home y End saltan al primer y último ítem", () => {
  assert.equal(nextMenuIndex(2, "Home", 5), 0);
  assert.equal(nextMenuIndex(1, "End", 5), 4);
});

test("Enter y Espacio activan la opción resaltada", () => {
  assert.equal(isMenuActivateKey("Enter"), true);
  assert.equal(isMenuActivateKey(" "), true);
  assert.equal(isMenuActivateKey("Escape"), false);
});

test("? y / se capturan fuera de campos de texto", () => {
  assert.equal(
    shouldHandleGlobalShortcut(
      { key: "?", altKey: false, ctrlKey: false, metaKey: false },
      null
    ),
    true
  );
  assert.equal(
    shouldHandleGlobalShortcut(
      { key: "/", altKey: true, ctrlKey: false, metaKey: false },
      null
    ),
    false
  );

  const input = { tagName: "INPUT", type: "text", isContentEditable: false };
  assert.equal(
    shouldHandleGlobalShortcut(
      { key: "/", altKey: false, ctrlKey: false, metaKey: false },
      input as unknown as EventTarget
    ),
    false
  );
});
