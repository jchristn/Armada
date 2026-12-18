from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.retune_class_enum import RetuneClassEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="DefinitionChange")

_WIRE_NAMES = camel_names(
    "Field",
    "Class",
    "Before",
    "After",
)


@_attrs_define
class DefinitionChange:
    """
    Attributes:
        field (str):
        class_ (None | RetuneClassEnum | Unset):
        before (None | str | Unset):
        after (None | str | Unset):
    """

    field: str
    class_: None | RetuneClassEnum | Unset = UNSET
    before: None | str | Unset = UNSET
    after: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        field = self.field

        class_: None | str | Unset
        if isinstance(self.class_, Unset):
            class_ = UNSET
        elif isinstance(self.class_, RetuneClassEnum):
            class_ = self.class_.value
        else:
            class_ = self.class_

        before: None | str | Unset
        if isinstance(self.before, Unset):
            before = UNSET
        else:
            before = self.before

        after: None | str | Unset
        if isinstance(self.after, Unset):
            after = UNSET
        else:
            after = self.after

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Field": field,
            }
        )
        if class_ is not UNSET:
            field_dict["Class"] = class_
        if before is not UNSET:
            field_dict["Before"] = before
        if after is not UNSET:
            field_dict["After"] = after

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        field = d.pop("Field")

        def _parse_class_(data: object) -> None | RetuneClassEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                class_type_0 = RetuneClassEnum(data)

                return class_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RetuneClassEnum | Unset, data)

        class_ = _parse_class_(d.pop("Class", UNSET))

        def _parse_before(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        before = _parse_before(d.pop("Before", UNSET))

        def _parse_after(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        after = _parse_after(d.pop("After", UNSET))

        definition_change = cls(
            field=field,
            class_=class_,
            before=before,
            after=after,
        )

        definition_change.additional_properties = d
        return definition_change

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
