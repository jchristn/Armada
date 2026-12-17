from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.git_hub_objective_source_type_enum import GitHubObjectiveSourceTypeEnum
from ..models.objective_status_enum import ObjectiveStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="GitHubObjectiveImportRequest")

_WIRE_NAMES = camel_names(
    "VesselId",
    "ObjectiveId",
    "SourceType",
    "Number",
    "StatusOverride",
)


@_attrs_define
class GitHubObjectiveImportRequest:
    """
    Attributes:
        vessel_id (None | str | Unset):
        objective_id (None | str | Unset):
        source_type (GitHubObjectiveSourceTypeEnum | Unset):
        number (int | Unset):
        status_override (None | ObjectiveStatusEnum | Unset):
    """

    vessel_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    source_type: GitHubObjectiveSourceTypeEnum | Unset = UNSET
    number: int | Unset = UNSET
    status_override: None | ObjectiveStatusEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        source_type: str | Unset = UNSET
        if not isinstance(self.source_type, Unset):
            source_type = self.source_type.value

        number = self.number

        status_override: None | str | Unset
        if isinstance(self.status_override, Unset):
            status_override = UNSET
        elif isinstance(self.status_override, ObjectiveStatusEnum):
            status_override = self.status_override.value
        else:
            status_override = self.status_override

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if source_type is not UNSET:
            field_dict["SourceType"] = source_type
        if number is not UNSET:
            field_dict["Number"] = number
        if status_override is not UNSET:
            field_dict["StatusOverride"] = status_override

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

        _source_type = d.pop("SourceType", UNSET)
        source_type: GitHubObjectiveSourceTypeEnum | Unset
        if isinstance(_source_type, Unset):
            source_type = UNSET
        else:
            source_type = GitHubObjectiveSourceTypeEnum(_source_type)

        number = d.pop("Number", UNSET)

        def _parse_status_override(data: object) -> None | ObjectiveStatusEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                status_override_type_0 = ObjectiveStatusEnum(data)

                return status_override_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ObjectiveStatusEnum | Unset, data)

        status_override = _parse_status_override(d.pop("StatusOverride", UNSET))

        git_hub_objective_import_request = cls(
            vessel_id=vessel_id,
            objective_id=objective_id,
            source_type=source_type,
            number=number,
            status_override=status_override,
        )

        git_hub_objective_import_request.additional_properties = d
        return git_hub_objective_import_request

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
