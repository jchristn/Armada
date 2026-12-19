---
type: "Reference"
title: "Armada entity ID prefixes: where the catalog is"
description: "Every id is a K-sortable PrettyId with a type prefix. The complete list is the *IdPrefix fields of src/Armada.Core/Constants.cs; do not copy it."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:28:25.7899120Z"
slug: "term-id-prefix-catalog"
category: "cat_muusxrxu_YBcdiRddqNsX3iS6xvM"
version: "2"
salience: "0.5"
---
Ids come from Constants.IdGenerator (GenerateKSortable(prefix, 24)), so they sort by creation time. A few prefixes stand on the model's _Id initializer instead of in Constants.

The ones met most: ten_ tenant, usr_ user, crd_ credential, flt_ fleet, vsl_ vessel, cpt_ captain, rlg_ runtime login, hbr_ Harbor, vyg_ voyage, msn_ mission, dck_ dock, mrg_ merge entry, evt_ event.
New in 2.0.0: emp_ employee, erv_ employee revision, aui_ authority item, ath_ conversation (kept from Ask threads), trn_ turn, rtk_ run token, lin_ lineage, frz_ freeze, gev_ guard event, sor_ standing order, wak_ wake, trg_ trigger, tsk_ task, cns_ consult, esc_ escalation, fnd_ finding, rpt_ report, sec_ secret, sgr_ secret grant, reg_ registry, atf_ artifact, swk_ scratch workspace, tls_ tool server.
Removed in 2.0.0: prs_ (personas), psm_ and orm_. Conversations carried over from planning and refinement sessions keep their psn_ and ors_ ids.
