from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ConversationEnumerateRequest")

_WIRE_NAMES = camel_names(
    "Search",
    "IncludeArchived",
    "SharedWithMe",
    "EmployeeId",
    "VesselId",
    "ObjectiveId",
    "FolderId",
    "Unfiled",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class ConversationEnumerateRequest:
    """
    Attributes:
        search (None | str | Unset):
        include_archived (bool | Unset):
        shared_with_me (bool | Unset):
        employee_id (None | str | Unset):
        vessel_id (None | str | Unset):
        objective_id (None | str | Unset):
        folder_id (None | str | Unset):
        unfiled (bool | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    search: None | str | Unset = UNSET
    include_archived: bool | Unset = UNSET
    shared_with_me: bool | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    folder_id: None | str | Unset = UNSET
    unfiled: bool | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        search: None | str | Unset
        if isinstance(self.search, Unset):
            search = UNSET
        else:
            search = self.search

        include_archived = self.include_archived

        shared_with_me = self.shared_with_me

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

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

        folder_id: None | str | Unset
        if isinstance(self.folder_id, Unset):
            folder_id = UNSET
        else:
            folder_id = self.folder_id

        unfiled = self.unfiled

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if search is not UNSET:
            field_dict["Search"] = search
        if include_archived is not UNSET:
            field_dict["IncludeArchived"] = include_archived
        if shared_with_me is not UNSET:
            field_dict["SharedWithMe"] = shared_with_me
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if folder_id is not UNSET:
            field_dict["FolderId"] = folder_id
        if unfiled is not UNSET:
            field_dict["Unfiled"] = unfiled
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_search(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        search = _parse_search(d.pop("Search", UNSET))

        include_archived = d.pop("IncludeArchived", UNSET)

        shared_with_me = d.pop("SharedWithMe", UNSET)

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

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

        def _parse_folder_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        folder_id = _parse_folder_id(d.pop("FolderId", UNSET))

        unfiled = d.pop("Unfiled", UNSET)

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        conversation_enumerate_request = cls(
            search=search,
            include_archived=include_archived,
            shared_with_me=shared_with_me,
            employee_id=employee_id,
            vessel_id=vessel_id,
            objective_id=objective_id,
            folder_id=folder_id,
            unfiled=unfiled,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        conversation_enumerate_request.additional_properties = d
        return conversation_enumerate_request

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
