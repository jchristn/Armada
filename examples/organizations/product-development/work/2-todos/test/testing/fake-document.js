// As much of a browser's document as one row needs.
export const fakeDocument = {
  createElement(name) {
    const listeners = {};
    return {
      name,
      children: [],
      attributes: {},
      replaceChildren(...children) { this.children = children; },
      setAttribute(key, value) { this.attributes[key] = value; },
      addEventListener(event, act) { listeners[event] = act; },
      fire(event, details) { listeners[event]?.(details); },
      focus() {}
    };
  }
};

export function press(item, label) {
  item.children.find((child) => child.name === 'button' && child.textContent === label).fire('click');
}
