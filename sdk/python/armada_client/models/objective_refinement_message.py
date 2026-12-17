from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ObjectiveRefinementMessage")

_WIRE_NAMES = camel_names(
    "Id",
    "ObjectiveRefinementSessionId",
    "ObjectiveId",
    "Role",
    "Sequence",
    "Content",
    "IsSelected",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
)


@_attrs_define
class ObjectiveRefinementMessage:
    """
    Attributes:
        id (str):
        objective_refinement_session_id (str):
        objective_id (str):
        role (str):
        sequence (int):
        content (str):
        is_selected (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
    """

    id: str
    objective_refinement_session_id: str
    objective_id: str
    role: str
    sequence: int
    content: str
    is_selected: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        objective_refinement_session_id = self.objective_refinement_session_id

        objective_id = self.objective_id

        role = self.role

        sequence = self.sequence

        content = self.content

        is_selected = self.is_selected

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "ObjectiveRefinementSessionId": objective_refinement_session_id,
                "ObjectiveId": objective_id,
                "Role": role,
                "Sequence": sequence,
                "Content": content,
                "IsSelected": is_selected,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        objective_refinement_session_id = d.pop("ObjectiveRefinementSessionId")

        objective_id = d.pop("ObjectiveId")

        role = d.pop("Role")

        sequence = d.pop("Sequence")

        content = d.pop("Content")

        is_selected = d.pop("IsSelected")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        objective_refinement_message = cls(
            id=id,
            objective_refinement_session_id=objective_refinement_session_id,
            objective_id=objective_id,
            role=role,
            sequence=sequence,
            content=content,
            is_selected=is_selected,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
        )

        objective_refinement_message.additional_properties = d
        return objective_refinement_message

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
