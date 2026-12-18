from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.trigger_fire_outcome_enum import TriggerFireOutcomeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="TriggerReceipt")

_WIRE_NAMES = camel_names(
    "Outcome",
    "StatusCode",
    "Message",
    "Code",
    "FireId",
)


@_attrs_define
class TriggerReceipt:
    """
    Attributes:
        outcome (TriggerFireOutcomeEnum):
        status_code (int):
        message (str):
        code (None | str | Unset):
        fire_id (None | str | Unset):
    """

    outcome: TriggerFireOutcomeEnum
    status_code: int
    message: str
    code: None | str | Unset = UNSET
    fire_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        outcome = self.outcome.value

        status_code = self.status_code

        message = self.message

        code: None | str | Unset
        if isinstance(self.code, Unset):
            code = UNSET
        else:
            code = self.code

        fire_id: None | str | Unset
        if isinstance(self.fire_id, Unset):
            fire_id = UNSET
        else:
            fire_id = self.fire_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Outcome": outcome,
                "StatusCode": status_code,
                "Message": message,
            }
        )
        if code is not UNSET:
            field_dict["Code"] = code
        if fire_id is not UNSET:
            field_dict["FireId"] = fire_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        outcome = TriggerFireOutcomeEnum(d.pop("Outcome"))

        status_code = d.pop("StatusCode")

        message = d.pop("Message")

        def _parse_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        code = _parse_code(d.pop("Code", UNSET))

        def _parse_fire_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fire_id = _parse_fire_id(d.pop("FireId", UNSET))

        trigger_receipt = cls(
            outcome=outcome,
            status_code=status_code,
            message=message,
            code=code,
            fire_id=fire_id,
        )

        trigger_receipt.additional_properties = d
        return trigger_receipt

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
