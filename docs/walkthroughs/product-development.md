# Product development: from an empty Admiral to its first work

The VP has a simple to-do app planned as two pieces, accounts and the list, each built, tested, reviewed and landed by a person before the next starts; then one small change goes the same way.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/product-development/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start). The app needs [Node.js](https://nodejs.org) 20 or later.

## 1. Apply it

The repository begins with two files: a README, and `REQUEST.md` with what you want in a few sentences.

```bash
cp -R examples/organizations/product-development/start ~/todo-start
git -C ~/todo-start init -b main
git -C ~/todo-start add -A
git -C ~/todo-start commit -m "What I want"
git clone --bare ~/todo-start ~/todo-app.git
armada fleet add To-do
armada vessel add todo-app ~/todo-app.git --fleet To-do
armada org apply examples/organizations/product-development/manifest.yaml --dry-run
armada org apply examples/organizations/product-development/manifest.yaml --grant-authority --reason "Try Product development"
armada org tree
```

**What you see.** The preview lists each hire. After the apply, **Organization**, **Org Chart** shows the To-do VP with four people below. The
same works from the Org Chart with **Apply a manifest**.

## 2. You ask for the app

```bash
armada executive say "To-do VP" "Build the to-do app that REQUEST.md describes." --follow
```

The VP writes down what will be built and what will not, and the Planner cuts it into pieces.

**What you see.** **Executives**, To-do VP: the conversation, and under it the voyage of the first piece. Open the voyage to see it go
through build, test and review.

## 3. You land each piece

**What you see.** **Needs You**: what is ready to land, with what the Reviewer said. Approve it, and the VP starts the next
piece. After the last one it says what works and how to start it.

## 4. You use it

```bash
git clone ~/todo-app.git ~/todo-app
cd ~/todo-app
npm start
```

**What you see.** The address of the app. Open it, create an account, and add, edit and remove a to-do. Create a second account in a private
window: its list is empty.

## 5. You ask for one small change

```bash
armada executive say "To-do VP" "Let me press Enter to save an edit." --follow
```

**What you see.** One piece this time, through the same three stages, and one more card in **Needs You**. Afterwards run `git pull` in `~/todo-app` and
start the app again.
