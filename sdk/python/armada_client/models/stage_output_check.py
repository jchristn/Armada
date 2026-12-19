from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.stage_output_check_kind_enum import StageOutputCheckKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="StageOutputCheck")

_WIRE_NAMES = camel_names(
    "Kind",
    "Limit",
)


@_attrs_define
class StageOutputCheck:
    """
    Attributes:
        kind (StageOutputCheckKindEnum):
        limit (int | None | Unset):
    """

    kind: StageOutputCheckKindEnum
    limit: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        limit: int | None | Unset
        if isinstance(self.limit, Unset):
            limit = UNSET
        else:
            limit = self.limit

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
            }
        )
        if limit is not UNSET:
            field_dict["Limit"] = limit

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = StageOutputCheckKindEnum(d.pop("Kind"))

        def _parse_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        limit = _parse_limit(d.pop("Limit", UNSET))

        stage_output_check = cls(
            kind=kind,
            limit=limit,
        )

        stage_output_check.additional_properties = d
        return stage_output_check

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
