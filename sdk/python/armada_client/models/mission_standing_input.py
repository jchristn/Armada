from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.mission_standing_input_next_step_params_type_0 import MissionStandingInputNextStepParamsType0
    from ..models.mission_standing_input_reason_params_type_0 import MissionStandingInputReasonParamsType0


T = TypeVar("T", bound="MissionStandingInput")

_WIRE_NAMES = camel_names(
    "Reason",
    "ReasonKey",
    "ReasonParams",
    "NextStep",
    "NextStepKey",
    "NextStepParams",
    "Command",
)


@_attrs_define
class MissionStandingInput:
    """
    Attributes:
        reason (None | str | Unset):
        reason_key (None | str | Unset):
        reason_params (MissionStandingInputReasonParamsType0 | None | Unset):
        next_step (str | Unset):
        next_step_key (None | str | Unset):
        next_step_params (MissionStandingInputNextStepParamsType0 | None | Unset):
        command (None | str | Unset):
    """

    reason: None | str | Unset = UNSET
    reason_key: None | str | Unset = UNSET
    reason_params: MissionStandingInputReasonParamsType0 | None | Unset = UNSET
    next_step: str | Unset = UNSET
    next_step_key: None | str | Unset = UNSET
    next_step_params: MissionStandingInputNextStepParamsType0 | None | Unset = UNSET
    command: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.mission_standing_input_next_step_params_type_0 import MissionStandingInputNextStepParamsType0  # noqa: PLC0415
        from ..models.mission_standing_input_reason_params_type_0 import MissionStandingInputReasonParamsType0  # noqa: PLC0415

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        reason_key: None | str | Unset
        if isinstance(self.reason_key, Unset):
            reason_key = UNSET
        else:
            reason_key = self.reason_key

        reason_params: dict[str, Any] | None | Unset
        if isinstance(self.reason_params, Unset):
            reason_params = UNSET
        elif isinstance(self.reason_params, MissionStandingInputReasonParamsType0):
            reason_params = self.reason_params.to_dict()
        else:
            reason_params = self.reason_params

        next_step = self.next_step

        next_step_key: None | str | Unset
        if isinstance(self.next_step_key, Unset):
            next_step_key = UNSET
        else:
            next_step_key = self.next_step_key

        next_step_params: dict[str, Any] | None | Unset
        if isinstance(self.next_step_params, Unset):
            next_step_params = UNSET
        elif isinstance(self.next_step_params, MissionStandingInputNextStepParamsType0):
            next_step_params = self.next_step_params.to_dict()
        else:
            next_step_params = self.next_step_params

        command: None | str | Unset
        if isinstance(self.command, Unset):
            command = UNSET
        else:
            command = self.command

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if reason_key is not UNSET:
            field_dict["ReasonKey"] = reason_key
        if reason_params is not UNSET:
            field_dict["ReasonParams"] = reason_params
        if next_step is not UNSET:
            field_dict["NextStep"] = next_step
        if next_step_key is not UNSET:
            field_dict["NextStepKey"] = next_step_key
        if next_step_params is not UNSET:
            field_dict["NextStepParams"] = next_step_params
        if command is not UNSET:
            field_dict["Command"] = command

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mission_standing_input_next_step_params_type_0 import MissionStandingInputNextStepParamsType0  # noqa: PLC0415
        from ..models.mission_standing_input_reason_params_type_0 import MissionStandingInputReasonParamsType0  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_reason_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason_key = _parse_reason_key(d.pop("ReasonKey", UNSET))

        def _parse_reason_params(data: object) -> MissionStandingInputReasonParamsType0 | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                reason_params_type_0 = MissionStandingInputReasonParamsType0.from_dict(data)

                return reason_params_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionStandingInputReasonParamsType0 | None | Unset, data)

        reason_params = _parse_reason_params(d.pop("ReasonParams", UNSET))

        next_step = d.pop("NextStep", UNSET)

        def _parse_next_step_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        next_step_key = _parse_next_step_key(d.pop("NextStepKey", UNSET))

        def _parse_next_step_params(data: object) -> MissionStandingInputNextStepParamsType0 | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                next_step_params_type_0 = MissionStandingInputNextStepParamsType0.from_dict(data)

                return next_step_params_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionStandingInputNextStepParamsType0 | None | Unset, data)

        next_step_params = _parse_next_step_params(d.pop("NextStepParams", UNSET))

        def _parse_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        command = _parse_command(d.pop("Command", UNSET))

        mission_standing_input = cls(
            reason=reason,
            reason_key=reason_key,
            reason_params=reason_params,
            next_step=next_step,
            next_step_key=next_step_key,
            next_step_params=next_step_params,
            command=command,
        )

        mission_standing_input.additional_properties = d
        return mission_standing_input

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
