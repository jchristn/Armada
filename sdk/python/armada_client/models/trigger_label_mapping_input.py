from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.objective_kind_enum import ObjectiveKindEnum
from ..models.objective_priority_enum import ObjectivePriorityEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="TriggerLabelMappingInput")

_WIRE_NAMES = camel_names(
    "Label",
    "Kind",
    "Priority",
)


@_attrs_define
class TriggerLabelMappingInput:
    """
    Attributes:
        label (str | Unset):
        kind (None | ObjectiveKindEnum | Unset):
        priority (None | ObjectivePriorityEnum | Unset):
    """

    label: str | Unset = UNSET
    kind: None | ObjectiveKindEnum | Unset = UNSET
    priority: None | ObjectivePriorityEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        label = self.label

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, ObjectiveKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        priority: None | str | Unset
        if isinstance(self.priority, Unset):
            priority = UNSET
        elif isinstance(self.priority, ObjectivePriorityEnum):
            priority = self.priority.value
        else:
            priority = self.priority

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if label is not UNSET:
            field_dict["Label"] = label
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if priority is not UNSET:
            field_dict["Priority"] = priority

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        label = d.pop("Label", UNSET)

        def _parse_kind(data: object) -> None | ObjectiveKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = ObjectiveKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ObjectiveKindEnum | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

        def _parse_priority(data: object) -> None | ObjectivePriorityEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                priority_type_0 = ObjectivePriorityEnum(data)

                return priority_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ObjectivePriorityEnum | Unset, data)

        priority = _parse_priority(d.pop("Priority", UNSET))

        trigger_label_mapping_input = cls(
            label=label,
            kind=kind,
            priority=priority,
        )

        trigger_label_mapping_input.additional_properties = d
        return trigger_label_mapping_input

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
