from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.architect_acceptance_criterion import ArchitectAcceptanceCriterion
    from ..models.worker_envelope import WorkerEnvelope


T = TypeVar("T", bound="ArchitectPlanMission")

_WIRE_NAMES = camel_names(
    "acceptanceCriteria",
    "validationCommands",
    "ownedPaths",
    "readsPaths",
    "waitForOtherMissions",
    "kind",
    "decisionIndexes",
    "title",
    "description",
    "parent",
    "branchStrategy",
    "workerEnvelope",
)


@_attrs_define
class ArchitectPlanMission:
    """
    Attributes:
        acceptance_criteria (list[ArchitectAcceptanceCriterion]):
        validation_commands (list[str]):
        owned_paths (list[str]):
        reads_paths (list[str]):
        wait_for_other_missions (bool):
        kind (None | str | Unset):
        decision_indexes (list[int] | None | Unset):
        title (None | str | Unset):
        description (None | str | Unset):
        parent (int | None | Unset):
        branch_strategy (None | str | Unset):
        worker_envelope (None | Unset | WorkerEnvelope):
    """

    acceptance_criteria: list[ArchitectAcceptanceCriterion]
    validation_commands: list[str]
    owned_paths: list[str]
    reads_paths: list[str]
    wait_for_other_missions: bool
    kind: None | str | Unset = UNSET
    decision_indexes: list[int] | None | Unset = UNSET
    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    parent: int | None | Unset = UNSET
    branch_strategy: None | str | Unset = UNSET
    worker_envelope: None | Unset | WorkerEnvelope = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.worker_envelope import WorkerEnvelope  # noqa: PLC0415

        acceptance_criteria = []
        for acceptance_criteria_item_data in self.acceptance_criteria:
            acceptance_criteria_item = acceptance_criteria_item_data.to_dict()
            acceptance_criteria.append(acceptance_criteria_item)

        validation_commands = self.validation_commands

        owned_paths = self.owned_paths

        reads_paths = self.reads_paths

        wait_for_other_missions = self.wait_for_other_missions

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        else:
            kind = self.kind

        decision_indexes: list[int] | None | Unset
        if isinstance(self.decision_indexes, Unset):
            decision_indexes = UNSET
        elif isinstance(self.decision_indexes, list):
            decision_indexes = self.decision_indexes

        else:
            decision_indexes = self.decision_indexes

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        parent: int | None | Unset
        if isinstance(self.parent, Unset):
            parent = UNSET
        else:
            parent = self.parent

        branch_strategy: None | str | Unset
        if isinstance(self.branch_strategy, Unset):
            branch_strategy = UNSET
        else:
            branch_strategy = self.branch_strategy

        worker_envelope: dict[str, Any] | None | Unset
        if isinstance(self.worker_envelope, Unset):
            worker_envelope = UNSET
        elif isinstance(self.worker_envelope, WorkerEnvelope):
            worker_envelope = self.worker_envelope.to_dict()
        else:
            worker_envelope = self.worker_envelope

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "acceptanceCriteria": acceptance_criteria,
                "validationCommands": validation_commands,
                "ownedPaths": owned_paths,
                "readsPaths": reads_paths,
                "waitForOtherMissions": wait_for_other_missions,
            }
        )
        if kind is not UNSET:
            field_dict["kind"] = kind
        if decision_indexes is not UNSET:
            field_dict["decisionIndexes"] = decision_indexes
        if title is not UNSET:
            field_dict["title"] = title
        if description is not UNSET:
            field_dict["description"] = description
        if parent is not UNSET:
            field_dict["parent"] = parent
        if branch_strategy is not UNSET:
            field_dict["branchStrategy"] = branch_strategy
        if worker_envelope is not UNSET:
            field_dict["workerEnvelope"] = worker_envelope

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.architect_acceptance_criterion import ArchitectAcceptanceCriterion  # noqa: PLC0415
        from ..models.worker_envelope import WorkerEnvelope  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        acceptance_criteria = []
        _acceptance_criteria = d.pop("acceptanceCriteria")
        for acceptance_criteria_item_data in _acceptance_criteria:
            acceptance_criteria_item = ArchitectAcceptanceCriterion.from_dict(acceptance_criteria_item_data)

            acceptance_criteria.append(acceptance_criteria_item)

        validation_commands = cast(list[str], d.pop("validationCommands"))

        owned_paths = cast(list[str], d.pop("ownedPaths"))

        reads_paths = cast(list[str], d.pop("readsPaths"))

        wait_for_other_missions = d.pop("waitForOtherMissions")

        def _parse_kind(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        kind = _parse_kind(d.pop("kind", UNSET))

        def _parse_decision_indexes(data: object) -> list[int] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                decision_indexes_type_0 = cast(list[int], data)

                return decision_indexes_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[int] | None | Unset, data)

        decision_indexes = _parse_decision_indexes(d.pop("decisionIndexes", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("title", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("description", UNSET))

        def _parse_parent(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        parent = _parse_parent(d.pop("parent", UNSET))

        def _parse_branch_strategy(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_strategy = _parse_branch_strategy(d.pop("branchStrategy", UNSET))

        def _parse_worker_envelope(data: object) -> None | Unset | WorkerEnvelope:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                worker_envelope_type_0 = WorkerEnvelope.from_dict(data)

                return worker_envelope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkerEnvelope, data)

        worker_envelope = _parse_worker_envelope(d.pop("workerEnvelope", UNSET))

        architect_plan_mission = cls(
            acceptance_criteria=acceptance_criteria,
            validation_commands=validation_commands,
            owned_paths=owned_paths,
            reads_paths=reads_paths,
            wait_for_other_missions=wait_for_other_missions,
            kind=kind,
            decision_indexes=decision_indexes,
            title=title,
            description=description,
            parent=parent,
            branch_strategy=branch_strategy,
            worker_envelope=worker_envelope,
        )

        architect_plan_mission.additional_properties = d
        return architect_plan_mission

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
