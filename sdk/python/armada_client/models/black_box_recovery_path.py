from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_severity_enum import BlackBoxSeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_action import BlackBoxAction
    from ..models.black_box_recovery_step import BlackBoxRecoveryStep


T = TypeVar("T", bound="BlackBoxRecoveryPath")

_WIRE_NAMES = camel_names(
    "Id",
    "Rank",
    "Title",
    "Preconditions",
    "Steps",
    "Risk",
    "DataLossRisk",
    "TrackedRuns",
    "Action",
    "ExpectedOutcome",
    "RuleId",
    "RunbookId",
    "RunbookTitle",
    "SuccessRate",
    "NotApplicableReason",
)


@_attrs_define
class BlackBoxRecoveryPath:
    """
    Attributes:
        id (str):
        rank (int):
        title (str):
        preconditions (list[str]):
        steps (list[BlackBoxRecoveryStep]):
        risk (BlackBoxSeverityEnum):
        data_loss_risk (bool):
        tracked_runs (int):
        action (BlackBoxAction | None | Unset):
        expected_outcome (None | str | Unset):
        rule_id (None | str | Unset):
        runbook_id (None | str | Unset):
        runbook_title (None | str | Unset):
        success_rate (float | None | Unset):
        not_applicable_reason (None | str | Unset):
    """

    id: str
    rank: int
    title: str
    preconditions: list[str]
    steps: list[BlackBoxRecoveryStep]
    risk: BlackBoxSeverityEnum
    data_loss_risk: bool
    tracked_runs: int
    action: BlackBoxAction | None | Unset = UNSET
    expected_outcome: None | str | Unset = UNSET
    rule_id: None | str | Unset = UNSET
    runbook_id: None | str | Unset = UNSET
    runbook_title: None | str | Unset = UNSET
    success_rate: float | None | Unset = UNSET
    not_applicable_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_action import BlackBoxAction  # noqa: PLC0415

        id = self.id

        rank = self.rank

        title = self.title

        preconditions = self.preconditions

        steps = []
        for steps_item_data in self.steps:
            steps_item = steps_item_data.to_dict()
            steps.append(steps_item)

        risk = self.risk.value

        data_loss_risk = self.data_loss_risk

        tracked_runs = self.tracked_runs

        action: dict[str, Any] | None | Unset
        if isinstance(self.action, Unset):
            action = UNSET
        elif isinstance(self.action, BlackBoxAction):
            action = self.action.to_dict()
        else:
            action = self.action

        expected_outcome: None | str | Unset
        if isinstance(self.expected_outcome, Unset):
            expected_outcome = UNSET
        else:
            expected_outcome = self.expected_outcome

        rule_id: None | str | Unset
        if isinstance(self.rule_id, Unset):
            rule_id = UNSET
        else:
            rule_id = self.rule_id

        runbook_id: None | str | Unset
        if isinstance(self.runbook_id, Unset):
            runbook_id = UNSET
        else:
            runbook_id = self.runbook_id

        runbook_title: None | str | Unset
        if isinstance(self.runbook_title, Unset):
            runbook_title = UNSET
        else:
            runbook_title = self.runbook_title

        success_rate: float | None | Unset
        if isinstance(self.success_rate, Unset):
            success_rate = UNSET
        else:
            success_rate = self.success_rate

        not_applicable_reason: None | str | Unset
        if isinstance(self.not_applicable_reason, Unset):
            not_applicable_reason = UNSET
        else:
            not_applicable_reason = self.not_applicable_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Rank": rank,
                "Title": title,
                "Preconditions": preconditions,
                "Steps": steps,
                "Risk": risk,
                "DataLossRisk": data_loss_risk,
                "TrackedRuns": tracked_runs,
            }
        )
        if action is not UNSET:
            field_dict["Action"] = action
        if expected_outcome is not UNSET:
            field_dict["ExpectedOutcome"] = expected_outcome
        if rule_id is not UNSET:
            field_dict["RuleId"] = rule_id
        if runbook_id is not UNSET:
            field_dict["RunbookId"] = runbook_id
        if runbook_title is not UNSET:
            field_dict["RunbookTitle"] = runbook_title
        if success_rate is not UNSET:
            field_dict["SuccessRate"] = success_rate
        if not_applicable_reason is not UNSET:
            field_dict["NotApplicableReason"] = not_applicable_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_action import BlackBoxAction  # noqa: PLC0415
        from ..models.black_box_recovery_step import BlackBoxRecoveryStep  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        rank = d.pop("Rank")

        title = d.pop("Title")

        preconditions = cast(list[str], d.pop("Preconditions"))

        steps = []
        _steps = d.pop("Steps")
        for steps_item_data in _steps:
            steps_item = BlackBoxRecoveryStep.from_dict(steps_item_data)

            steps.append(steps_item)

        risk = BlackBoxSeverityEnum(d.pop("Risk"))

        data_loss_risk = d.pop("DataLossRisk")

        tracked_runs = d.pop("TrackedRuns")

        def _parse_action(data: object) -> BlackBoxAction | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                action_type_0 = BlackBoxAction.from_dict(data)

                return action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxAction | None | Unset, data)

        action = _parse_action(d.pop("Action", UNSET))

        def _parse_expected_outcome(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        expected_outcome = _parse_expected_outcome(d.pop("ExpectedOutcome", UNSET))

        def _parse_rule_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rule_id = _parse_rule_id(d.pop("RuleId", UNSET))

        def _parse_runbook_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runbook_id = _parse_runbook_id(d.pop("RunbookId", UNSET))

        def _parse_runbook_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runbook_title = _parse_runbook_title(d.pop("RunbookTitle", UNSET))

        def _parse_success_rate(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        success_rate = _parse_success_rate(d.pop("SuccessRate", UNSET))

        def _parse_not_applicable_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        not_applicable_reason = _parse_not_applicable_reason(d.pop("NotApplicableReason", UNSET))

        black_box_recovery_path = cls(
            id=id,
            rank=rank,
            title=title,
            preconditions=preconditions,
            steps=steps,
            risk=risk,
            data_loss_risk=data_loss_risk,
            tracked_runs=tracked_runs,
            action=action,
            expected_outcome=expected_outcome,
            rule_id=rule_id,
            runbook_id=runbook_id,
            runbook_title=runbook_title,
            success_rate=success_rate,
            not_applicable_reason=not_applicable_reason,
        )

        black_box_recovery_path.additional_properties = d
        return black_box_recovery_path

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
