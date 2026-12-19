from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ReleasePackage")

_WIRE_NAMES = camel_names(
    "ReleaseId",
    "Ordinal",
    "RegistryId",
    "Package",
    "FileName",
    "SizeBytes",
    "Verified",
    "ArtifactId",
    "Sha256",
    "Digest",
    "PublishIntentId",
)


@_attrs_define
class ReleasePackage:
    """
    Attributes:
        release_id (str):
        ordinal (int):
        registry_id (str):
        package (str):
        file_name (str):
        size_bytes (int):
        verified (bool):
        artifact_id (None | str | Unset):
        sha_256 (None | str | Unset):
        digest (None | str | Unset):
        publish_intent_id (None | str | Unset):
    """

    release_id: str
    ordinal: int
    registry_id: str
    package: str
    file_name: str
    size_bytes: int
    verified: bool
    artifact_id: None | str | Unset = UNSET
    sha_256: None | str | Unset = UNSET
    digest: None | str | Unset = UNSET
    publish_intent_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        release_id = self.release_id

        ordinal = self.ordinal

        registry_id = self.registry_id

        package = self.package

        file_name = self.file_name

        size_bytes = self.size_bytes

        verified = self.verified

        artifact_id: None | str | Unset
        if isinstance(self.artifact_id, Unset):
            artifact_id = UNSET
        else:
            artifact_id = self.artifact_id

        sha_256: None | str | Unset
        if isinstance(self.sha_256, Unset):
            sha_256 = UNSET
        else:
            sha_256 = self.sha_256

        digest: None | str | Unset
        if isinstance(self.digest, Unset):
            digest = UNSET
        else:
            digest = self.digest

        publish_intent_id: None | str | Unset
        if isinstance(self.publish_intent_id, Unset):
            publish_intent_id = UNSET
        else:
            publish_intent_id = self.publish_intent_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ReleaseId": release_id,
                "Ordinal": ordinal,
                "RegistryId": registry_id,
                "Package": package,
                "FileName": file_name,
                "SizeBytes": size_bytes,
                "Verified": verified,
            }
        )
        if artifact_id is not UNSET:
            field_dict["ArtifactId"] = artifact_id
        if sha_256 is not UNSET:
            field_dict["Sha256"] = sha_256
        if digest is not UNSET:
            field_dict["Digest"] = digest
        if publish_intent_id is not UNSET:
            field_dict["PublishIntentId"] = publish_intent_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        release_id = d.pop("ReleaseId")

        ordinal = d.pop("Ordinal")

        registry_id = d.pop("RegistryId")

        package = d.pop("Package")

        file_name = d.pop("FileName")

        size_bytes = d.pop("SizeBytes")

        verified = d.pop("Verified")

        def _parse_artifact_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        artifact_id = _parse_artifact_id(d.pop("ArtifactId", UNSET))

        def _parse_sha_256(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        sha_256 = _parse_sha_256(d.pop("Sha256", UNSET))

        def _parse_digest(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        digest = _parse_digest(d.pop("Digest", UNSET))

        def _parse_publish_intent_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        publish_intent_id = _parse_publish_intent_id(d.pop("PublishIntentId", UNSET))

        release_package = cls(
            release_id=release_id,
            ordinal=ordinal,
            registry_id=registry_id,
            package=package,
            file_name=file_name,
            size_bytes=size_bytes,
            verified=verified,
            artifact_id=artifact_id,
            sha_256=sha_256,
            digest=digest,
            publish_intent_id=publish_intent_id,
        )

        release_package.additional_properties = d
        return release_package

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
