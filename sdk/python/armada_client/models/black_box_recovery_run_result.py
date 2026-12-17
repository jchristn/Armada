from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.black_box_recovery_step import BlackBoxRecoveryStep
    from ..models.black_box_recovery_step_result import BlackBoxRecoveryStepResult


T = TypeVar("T", bound="BlackBoxRecoveryRunResult")

_WIRE_NAMES = camel_names(
    "EntryId",
    "PathId",
    "DryRun",
    "Plan",
    "StepResults",
    "Succeeded",
    "Refused",
    "UnmetPreconditions",
    "ConfirmToken",
    "ConfirmTokenExpiresUtc",
    "Message",
)


@_attrs_define
class BlackBoxRecoveryRunResult:
    """
    Attributes:
        entry_id (str):
        path_id (str):
        dry_run (bool):
        plan (list[BlackBoxRecoveryStep]):
        step_results (list[BlackBoxRecoveryStepResult]):
        succeeded (bool):
        refused (bool):
        unmet_preconditions (list[str]):
        confirm_token (None | str | Unset):
        confirm_token_expires_utc (datetime.datetime | None | Unset):
        message (None | str | Unset):
    """

    entry_id: str
    path_id: str
    dry_run: bool
    plan: list[BlackBoxRecoveryStep]
    step_results: list[BlackBoxRecoveryStepResult]
    succeeded: bool
    refused: bool
    unmet_preconditions: list[str]
    confirm_token: None | str | Unset = UNSET
    confirm_token_expires_utc: datetime.datetime | None | Unset = UNSET
    message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        entry_id = self.entry_id

        path_id = self.path_id

        dry_run = self.dry_run

        plan = []
        for plan_item_data in self.plan:
            plan_item = plan_item_data.to_dict()
            plan.append(plan_item)

        step_results = []
        for step_results_item_data in self.step_results:
            step_results_item = step_results_item_data.to_dict()
            step_results.append(step_results_item)

        succeeded = self.succeeded

        refused = self.refused

        unmet_preconditions = self.unmet_preconditions

        confirm_token: None | str | Unset
        if isinstance(self.confirm_token, Unset):
            confirm_token = UNSET
        else:
            confirm_token = self.confirm_token

        confirm_token_expires_utc: None | str | Unset
        if isinstance(self.confirm_token_expires_utc, Unset):
            confirm_token_expires_utc = UNSET
        elif isinstance(self.confirm_token_expires_utc, datetime.datetime):
            confirm_token_expires_utc = utc_text(self.confirm_token_expires_utc)
        else:
            confirm_token_expires_utc = self.confirm_token_expires_utc

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EntryId": entry_id,
                "PathId": path_id,
                "DryRun": dry_run,
                "Plan": plan,
                "StepResults": step_results,
                "Succeeded": succeeded,
                "Refused": refused,
                "UnmetPreconditions": unmet_preconditions,
            }
        )
        if confirm_token is not UNSET:
            field_dict["ConfirmToken"] = confirm_token
        if confirm_token_expires_utc is not UNSET:
            field_dict["ConfirmTokenExpiresUtc"] = confirm_token_expires_utc
        if message is not UNSET:
            field_dict["Message"] = message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_recovery_step import BlackBoxRecoveryStep  # noqa: PLC0415
        from ..models.black_box_recovery_step_result import BlackBoxRecoveryStepResult  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        entry_id = d.pop("EntryId")

        path_id = d.pop("PathId")

        dry_run = d.pop("DryRun")

        plan = []
        _plan = d.pop("Plan")
        for plan_item_data in _plan:
            plan_item = BlackBoxRecoveryStep.from_dict(plan_item_data)

            plan.append(plan_item)

        step_results = []
        _step_results = d.pop("StepResults")
        for step_results_item_data in _step_results:
            step_results_item = BlackBoxRecoveryStepResult.from_dict(step_results_item_data)

            step_results.append(step_results_item)

        succeeded = d.pop("Succeeded")

        refused = d.pop("Refused")

        unmet_preconditions = cast(list[str], d.pop("UnmetPreconditions"))

        def _parse_confirm_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        confirm_token = _parse_confirm_token(d.pop("ConfirmToken", UNSET))

        def _parse_confirm_token_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                confirm_token_expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return confirm_token_expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        confirm_token_expires_utc = _parse_confirm_token_expires_utc(d.pop("ConfirmTokenExpiresUtc", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        black_box_recovery_run_result = cls(
            entry_id=entry_id,
            path_id=path_id,
            dry_run=dry_run,
            plan=plan,
            step_results=step_results,
            succeeded=succeeded,
            refused=refused,
            unmet_preconditions=unmet_preconditions,
            confirm_token=confirm_token,
            confirm_token_expires_utc=confirm_token_expires_utc,
            message=message,
        )

        black_box_recovery_run_result.additional_properties = d
        return black_box_recovery_run_result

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
