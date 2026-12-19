from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.plan_slice_finding_code_enum import PlanSliceFindingCodeEnum
from ..wire import camel_names

T = TypeVar("T", bound="PlanSliceFinding")

_WIRE_NAMES = camel_names(
    "Slice",
    "Field",
    "Code",
    "Message",
)


@_attrs_define
class PlanSliceFinding:
    """
    Attributes:
        slice_ (int):
        field (str):
        code (PlanSliceFindingCodeEnum):
        message (str):
    """

    slice_: int
    field: str
    code: PlanSliceFindingCodeEnum
    message: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        slice_ = self.slice_

        field = self.field

        code = self.code.value

        message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Slice": slice_,
                "Field": field,
                "Code": code,
                "Message": message,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        slice_ = d.pop("Slice")

        field = d.pop("Field")

        code = PlanSliceFindingCodeEnum(d.pop("Code"))

        message = d.pop("Message")

        plan_slice_finding = cls(
            slice_=slice_,
            field=field,
            code=code,
            message=message,
        )

        plan_slice_finding.additional_properties = d
        return plan_slice_finding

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
