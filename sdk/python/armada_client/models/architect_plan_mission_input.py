from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.architect_acceptance_criterion_input import ArchitectAcceptanceCriterionInput
    from ..models.captain_target_input import CaptainTargetInput
    from ..models.slice_estimate_input import SliceEstimateInput
    from ..models.worker_envelope_input import WorkerEnvelopeInput


T = TypeVar("T", bound="ArchitectPlanMissionInput")

_WIRE_NAMES = camel_names(
    "kind",
    "acceptanceCriteria",
    "decisionIndexes",
    "validationCommands",
    "title",
    "description",
    "parent",
    "ownedPaths",
    "readsPaths",
    "branchStrategy",
    "waitForOtherMissions",
    "workerEnvelope",
    "duty",
    "employee",
    "captainTarget",
    "tier",
    "estimate",
    "verifier",
)


@_attrs_define
class ArchitectPlanMissionInput:
    """
    Attributes:
        kind (None | str | Unset):
        acceptance_criteria (list[ArchitectAcceptanceCriterionInput] | Unset):
        decision_indexes (list[int] | None | Unset):
        validation_commands (list[str] | Unset):
        title (None | str | Unset):
        description (None | str | Unset):
        parent (int | None | Unset):
        owned_paths (list[str] | Unset):
        reads_paths (list[str] | Unset):
        branch_strategy (None | str | Unset):
        wait_for_other_missions (bool | Unset):
        worker_envelope (None | Unset | WorkerEnvelopeInput):
        duty (None | str | Unset):
        employee (None | str | Unset):
        captain_target (CaptainTargetInput | None | Unset):
        tier (None | str | Unset):
        estimate (None | SliceEstimateInput | Unset):
        verifier (None | str | Unset):
    """

    kind: None | str | Unset = UNSET
    acceptance_criteria: list[ArchitectAcceptanceCriterionInput] | Unset = UNSET
    decision_indexes: list[int] | None | Unset = UNSET
    validation_commands: list[str] | Unset = UNSET
    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    parent: int | None | Unset = UNSET
    owned_paths: list[str] | Unset = UNSET
    reads_paths: list[str] | Unset = UNSET
    branch_strategy: None | str | Unset = UNSET
    wait_for_other_missions: bool | Unset = UNSET
    worker_envelope: None | Unset | WorkerEnvelopeInput = UNSET
    duty: None | str | Unset = UNSET
    employee: None | str | Unset = UNSET
    captain_target: CaptainTargetInput | None | Unset = UNSET
    tier: None | str | Unset = UNSET
    estimate: None | SliceEstimateInput | Unset = UNSET
    verifier: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415
        from ..models.slice_estimate_input import SliceEstimateInput  # noqa: PLC0415
        from ..models.worker_envelope_input import WorkerEnvelopeInput  # noqa: PLC0415

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        else:
            kind = self.kind

        acceptance_criteria: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.acceptance_criteria, Unset):
            acceptance_criteria = []
            for acceptance_criteria_item_data in self.acceptance_criteria:
                acceptance_criteria_item = acceptance_criteria_item_data.to_dict()
                acceptance_criteria.append(acceptance_criteria_item)

        decision_indexes: list[int] | None | Unset
        if isinstance(self.decision_indexes, Unset):
            decision_indexes = UNSET
        elif isinstance(self.decision_indexes, list):
            decision_indexes = self.decision_indexes

        else:
            decision_indexes = self.decision_indexes

        validation_commands: list[str] | Unset = UNSET
        if not isinstance(self.validation_commands, Unset):
            validation_commands = self.validation_commands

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

        owned_paths: list[str] | Unset = UNSET
        if not isinstance(self.owned_paths, Unset):
            owned_paths = self.owned_paths

        reads_paths: list[str] | Unset = UNSET
        if not isinstance(self.reads_paths, Unset):
            reads_paths = self.reads_paths

        branch_strategy: None | str | Unset
        if isinstance(self.branch_strategy, Unset):
            branch_strategy = UNSET
        else:
            branch_strategy = self.branch_strategy

        wait_for_other_missions = self.wait_for_other_missions

        worker_envelope: dict[str, Any] | None | Unset
        if isinstance(self.worker_envelope, Unset):
            worker_envelope = UNSET
        elif isinstance(self.worker_envelope, WorkerEnvelopeInput):
            worker_envelope = self.worker_envelope.to_dict()
        else:
            worker_envelope = self.worker_envelope

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        else:
            duty = self.duty

        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

        captain_target: dict[str, Any] | None | Unset
        if isinstance(self.captain_target, Unset):
            captain_target = UNSET
        elif isinstance(self.captain_target, CaptainTargetInput):
            captain_target = self.captain_target.to_dict()
        else:
            captain_target = self.captain_target

        tier: None | str | Unset
        if isinstance(self.tier, Unset):
            tier = UNSET
        else:
            tier = self.tier

        estimate: dict[str, Any] | None | Unset
        if isinstance(self.estimate, Unset):
            estimate = UNSET
        elif isinstance(self.estimate, SliceEstimateInput):
            estimate = self.estimate.to_dict()
        else:
            estimate = self.estimate

        verifier: None | str | Unset
        if isinstance(self.verifier, Unset):
            verifier = UNSET
        else:
            verifier = self.verifier

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if kind is not UNSET:
            field_dict["kind"] = kind
        if acceptance_criteria is not UNSET:
            field_dict["acceptanceCriteria"] = acceptance_criteria
        if decision_indexes is not UNSET:
            field_dict["decisionIndexes"] = decision_indexes
        if validation_commands is not UNSET:
            field_dict["validationCommands"] = validation_commands
        if title is not UNSET:
            field_dict["title"] = title
        if description is not UNSET:
            field_dict["description"] = description
        if parent is not UNSET:
            field_dict["parent"] = parent
        if owned_paths is not UNSET:
            field_dict["ownedPaths"] = owned_paths
        if reads_paths is not UNSET:
            field_dict["readsPaths"] = reads_paths
        if branch_strategy is not UNSET:
            field_dict["branchStrategy"] = branch_strategy
        if wait_for_other_missions is not UNSET:
            field_dict["waitForOtherMissions"] = wait_for_other_missions
        if worker_envelope is not UNSET:
            field_dict["workerEnvelope"] = worker_envelope
        if duty is not UNSET:
            field_dict["duty"] = duty
        if employee is not UNSET:
            field_dict["employee"] = employee
        if captain_target is not UNSET:
            field_dict["captainTarget"] = captain_target
        if tier is not UNSET:
            field_dict["tier"] = tier
        if estimate is not UNSET:
            field_dict["estimate"] = estimate
        if verifier is not UNSET:
            field_dict["verifier"] = verifier

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.architect_acceptance_criterion_input import ArchitectAcceptanceCriterionInput  # noqa: PLC0415
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415
        from ..models.slice_estimate_input import SliceEstimateInput  # noqa: PLC0415
        from ..models.worker_envelope_input import WorkerEnvelopeInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_kind(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        kind = _parse_kind(d.pop("kind", UNSET))

        _acceptance_criteria = d.pop("acceptanceCriteria", UNSET)
        acceptance_criteria: list[ArchitectAcceptanceCriterionInput] | Unset = UNSET
        if _acceptance_criteria is not UNSET:
            acceptance_criteria = []
            for acceptance_criteria_item_data in _acceptance_criteria:
                acceptance_criteria_item = ArchitectAcceptanceCriterionInput.from_dict(acceptance_criteria_item_data)

                acceptance_criteria.append(acceptance_criteria_item)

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

        validation_commands = cast(list[str], d.pop("validationCommands", UNSET))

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

        owned_paths = cast(list[str], d.pop("ownedPaths", UNSET))

        reads_paths = cast(list[str], d.pop("readsPaths", UNSET))

        def _parse_branch_strategy(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_strategy = _parse_branch_strategy(d.pop("branchStrategy", UNSET))

        wait_for_other_missions = d.pop("waitForOtherMissions", UNSET)

        def _parse_worker_envelope(data: object) -> None | Unset | WorkerEnvelopeInput:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                worker_envelope_type_0 = WorkerEnvelopeInput.from_dict(data)

                return worker_envelope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkerEnvelopeInput, data)

        worker_envelope = _parse_worker_envelope(d.pop("workerEnvelope", UNSET))

        def _parse_duty(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        duty = _parse_duty(d.pop("duty", UNSET))

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("employee", UNSET))

        def _parse_captain_target(data: object) -> CaptainTargetInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                captain_target_type_0 = CaptainTargetInput.from_dict(data)

                return captain_target_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTargetInput | None | Unset, data)

        captain_target = _parse_captain_target(d.pop("captainTarget", UNSET))

        def _parse_tier(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tier = _parse_tier(d.pop("tier", UNSET))

        def _parse_estimate(data: object) -> None | SliceEstimateInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                estimate_type_0 = SliceEstimateInput.from_dict(data)

                return estimate_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | SliceEstimateInput | Unset, data)

        estimate = _parse_estimate(d.pop("estimate", UNSET))

        def _parse_verifier(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verifier = _parse_verifier(d.pop("verifier", UNSET))

        architect_plan_mission_input = cls(
            kind=kind,
            acceptance_criteria=acceptance_criteria,
            decision_indexes=decision_indexes,
            validation_commands=validation_commands,
            title=title,
            description=description,
            parent=parent,
            owned_paths=owned_paths,
            reads_paths=reads_paths,
            branch_strategy=branch_strategy,
            wait_for_other_missions=wait_for_other_missions,
            worker_envelope=worker_envelope,
            duty=duty,
            employee=employee,
            captain_target=captain_target,
            tier=tier,
            estimate=estimate,
            verifier=verifier,
        )

        architect_plan_mission_input.additional_properties = d
        return architect_plan_mission_input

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
