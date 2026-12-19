from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ScratchWorkspaceRequest")

_WIRE_NAMES = camel_names(
    "SeedArtifactIds",
    "Persistent",
    "Template",
)


@_attrs_define
class ScratchWorkspaceRequest:
    """
    Attributes:
        seed_artifact_ids (list[str]):
        persistent (bool):
        template (None | str | Unset):
    """

    seed_artifact_ids: list[str]
    persistent: bool
    template: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        seed_artifact_ids = self.seed_artifact_ids

        persistent = self.persistent

        template: None | str | Unset
        if isinstance(self.template, Unset):
            template = UNSET
        else:
            template = self.template

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "SeedArtifactIds": seed_artifact_ids,
                "Persistent": persistent,
            }
        )
        if template is not UNSET:
            field_dict["Template"] = template

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        seed_artifact_ids = cast(list[str], d.pop("SeedArtifactIds"))

        persistent = d.pop("Persistent")

        def _parse_template(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        template = _parse_template(d.pop("Template", UNSET))

        scratch_workspace_request = cls(
            seed_artifact_ids=seed_artifact_ids,
            persistent=persistent,
            template=template,
        )

        scratch_workspace_request.additional_properties = d
        return scratch_workspace_request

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
