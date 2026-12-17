from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.deployment_status_enum import DeploymentStatusEnum
from ..models.deployment_verification_status_enum import DeploymentVerificationStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.request_history_summary_result import RequestHistorySummaryResult


T = TypeVar("T", bound="Deployment")

_WIRE_NAMES = camel_names(
    "Id",
    "Title",
    "Status",
    "VerificationStatus",
    "ApprovalRequired",
    "CheckRunIds",
    "CreatedUtc",
    "MonitoringFailureCount",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "VesselId",
    "WorkflowProfileId",
    "EnvironmentId",
    "EnvironmentName",
    "ReleaseId",
    "MissionId",
    "VoyageId",
    "SourceRef",
    "Summary",
    "Notes",
    "ApprovedByUserId",
    "ApprovedUtc",
    "ApprovalComment",
    "DeployCheckRunId",
    "SmokeTestCheckRunId",
    "HealthCheckRunId",
    "DeploymentVerificationCheckRunId",
    "RollbackCheckRunId",
    "RollbackVerificationCheckRunId",
    "RequestHistorySummary",
    "StartedUtc",
    "CompletedUtc",
    "VerifiedUtc",
    "RolledBackUtc",
    "MonitoringWindowEndsUtc",
    "LastMonitoredUtc",
    "LastRegressionAlertUtc",
    "LatestMonitoringSummary",
)


@_attrs_define
class Deployment:
    """
    Attributes:
        id (str):
        title (str):
        status (DeploymentStatusEnum):
        verification_status (DeploymentVerificationStatusEnum):
        approval_required (bool):
        check_run_ids (list[str]):
        created_utc (datetime.datetime):
        monitoring_failure_count (int):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        vessel_id (None | str | Unset):
        workflow_profile_id (None | str | Unset):
        environment_id (None | str | Unset):
        environment_name (None | str | Unset):
        release_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        source_ref (None | str | Unset):
        summary (None | str | Unset):
        notes (None | str | Unset):
        approved_by_user_id (None | str | Unset):
        approved_utc (datetime.datetime | None | Unset):
        approval_comment (None | str | Unset):
        deploy_check_run_id (None | str | Unset):
        smoke_test_check_run_id (None | str | Unset):
        health_check_run_id (None | str | Unset):
        deployment_verification_check_run_id (None | str | Unset):
        rollback_check_run_id (None | str | Unset):
        rollback_verification_check_run_id (None | str | Unset):
        request_history_summary (None | RequestHistorySummaryResult | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
        verified_utc (datetime.datetime | None | Unset):
        rolled_back_utc (datetime.datetime | None | Unset):
        monitoring_window_ends_utc (datetime.datetime | None | Unset):
        last_monitored_utc (datetime.datetime | None | Unset):
        last_regression_alert_utc (datetime.datetime | None | Unset):
        latest_monitoring_summary (None | str | Unset):
    """

    id: str
    title: str
    status: DeploymentStatusEnum
    verification_status: DeploymentVerificationStatusEnum
    approval_required: bool
    check_run_ids: list[str]
    created_utc: datetime.datetime
    monitoring_failure_count: int
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    environment_id: None | str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    release_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    source_ref: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    notes: None | str | Unset = UNSET
    approved_by_user_id: None | str | Unset = UNSET
    approved_utc: datetime.datetime | None | Unset = UNSET
    approval_comment: None | str | Unset = UNSET
    deploy_check_run_id: None | str | Unset = UNSET
    smoke_test_check_run_id: None | str | Unset = UNSET
    health_check_run_id: None | str | Unset = UNSET
    deployment_verification_check_run_id: None | str | Unset = UNSET
    rollback_check_run_id: None | str | Unset = UNSET
    rollback_verification_check_run_id: None | str | Unset = UNSET
    request_history_summary: None | RequestHistorySummaryResult | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    verified_utc: datetime.datetime | None | Unset = UNSET
    rolled_back_utc: datetime.datetime | None | Unset = UNSET
    monitoring_window_ends_utc: datetime.datetime | None | Unset = UNSET
    last_monitored_utc: datetime.datetime | None | Unset = UNSET
    last_regression_alert_utc: datetime.datetime | None | Unset = UNSET
    latest_monitoring_summary: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.request_history_summary_result import RequestHistorySummaryResult  # noqa: PLC0415

        id = self.id

        title = self.title

        status = self.status.value

        verification_status = self.verification_status.value

        approval_required = self.approval_required

        check_run_ids = self.check_run_ids

        created_utc = utc_text(self.created_utc)

        monitoring_failure_count = self.monitoring_failure_count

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

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        workflow_profile_id: None | str | Unset
        if isinstance(self.workflow_profile_id, Unset):
            workflow_profile_id = UNSET
        else:
            workflow_profile_id = self.workflow_profile_id

        environment_id: None | str | Unset
        if isinstance(self.environment_id, Unset):
            environment_id = UNSET
        else:
            environment_id = self.environment_id

        environment_name: None | str | Unset
        if isinstance(self.environment_name, Unset):
            environment_name = UNSET
        else:
            environment_name = self.environment_name

        release_id: None | str | Unset
        if isinstance(self.release_id, Unset):
            release_id = UNSET
        else:
            release_id = self.release_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        source_ref: None | str | Unset
        if isinstance(self.source_ref, Unset):
            source_ref = UNSET
        else:
            source_ref = self.source_ref

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        notes: None | str | Unset
        if isinstance(self.notes, Unset):
            notes = UNSET
        else:
            notes = self.notes

        approved_by_user_id: None | str | Unset
        if isinstance(self.approved_by_user_id, Unset):
            approved_by_user_id = UNSET
        else:
            approved_by_user_id = self.approved_by_user_id

        approved_utc: None | str | Unset
        if isinstance(self.approved_utc, Unset):
            approved_utc = UNSET
        elif isinstance(self.approved_utc, datetime.datetime):
            approved_utc = utc_text(self.approved_utc)
        else:
            approved_utc = self.approved_utc

        approval_comment: None | str | Unset
        if isinstance(self.approval_comment, Unset):
            approval_comment = UNSET
        else:
            approval_comment = self.approval_comment

        deploy_check_run_id: None | str | Unset
        if isinstance(self.deploy_check_run_id, Unset):
            deploy_check_run_id = UNSET
        else:
            deploy_check_run_id = self.deploy_check_run_id

        smoke_test_check_run_id: None | str | Unset
        if isinstance(self.smoke_test_check_run_id, Unset):
            smoke_test_check_run_id = UNSET
        else:
            smoke_test_check_run_id = self.smoke_test_check_run_id

        health_check_run_id: None | str | Unset
        if isinstance(self.health_check_run_id, Unset):
            health_check_run_id = UNSET
        else:
            health_check_run_id = self.health_check_run_id

        deployment_verification_check_run_id: None | str | Unset
        if isinstance(self.deployment_verification_check_run_id, Unset):
            deployment_verification_check_run_id = UNSET
        else:
            deployment_verification_check_run_id = self.deployment_verification_check_run_id

        rollback_check_run_id: None | str | Unset
        if isinstance(self.rollback_check_run_id, Unset):
            rollback_check_run_id = UNSET
        else:
            rollback_check_run_id = self.rollback_check_run_id

        rollback_verification_check_run_id: None | str | Unset
        if isinstance(self.rollback_verification_check_run_id, Unset):
            rollback_verification_check_run_id = UNSET
        else:
            rollback_verification_check_run_id = self.rollback_verification_check_run_id

        request_history_summary: dict[str, Any] | None | Unset
        if isinstance(self.request_history_summary, Unset):
            request_history_summary = UNSET
        elif isinstance(self.request_history_summary, RequestHistorySummaryResult):
            request_history_summary = self.request_history_summary.to_dict()
        else:
            request_history_summary = self.request_history_summary

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        verified_utc: None | str | Unset
        if isinstance(self.verified_utc, Unset):
            verified_utc = UNSET
        elif isinstance(self.verified_utc, datetime.datetime):
            verified_utc = utc_text(self.verified_utc)
        else:
            verified_utc = self.verified_utc

        rolled_back_utc: None | str | Unset
        if isinstance(self.rolled_back_utc, Unset):
            rolled_back_utc = UNSET
        elif isinstance(self.rolled_back_utc, datetime.datetime):
            rolled_back_utc = utc_text(self.rolled_back_utc)
        else:
            rolled_back_utc = self.rolled_back_utc

        monitoring_window_ends_utc: None | str | Unset
        if isinstance(self.monitoring_window_ends_utc, Unset):
            monitoring_window_ends_utc = UNSET
        elif isinstance(self.monitoring_window_ends_utc, datetime.datetime):
            monitoring_window_ends_utc = utc_text(self.monitoring_window_ends_utc)
        else:
            monitoring_window_ends_utc = self.monitoring_window_ends_utc

        last_monitored_utc: None | str | Unset
        if isinstance(self.last_monitored_utc, Unset):
            last_monitored_utc = UNSET
        elif isinstance(self.last_monitored_utc, datetime.datetime):
            last_monitored_utc = utc_text(self.last_monitored_utc)
        else:
            last_monitored_utc = self.last_monitored_utc

        last_regression_alert_utc: None | str | Unset
        if isinstance(self.last_regression_alert_utc, Unset):
            last_regression_alert_utc = UNSET
        elif isinstance(self.last_regression_alert_utc, datetime.datetime):
            last_regression_alert_utc = utc_text(self.last_regression_alert_utc)
        else:
            last_regression_alert_utc = self.last_regression_alert_utc

        latest_monitoring_summary: None | str | Unset
        if isinstance(self.latest_monitoring_summary, Unset):
            latest_monitoring_summary = UNSET
        else:
            latest_monitoring_summary = self.latest_monitoring_summary

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Title": title,
                "Status": status,
                "VerificationStatus": verification_status,
                "ApprovalRequired": approval_required,
                "CheckRunIds": check_run_ids,
                "CreatedUtc": created_utc,
                "MonitoringFailureCount": monitoring_failure_count,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if environment_id is not UNSET:
            field_dict["EnvironmentId"] = environment_id
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if release_id is not UNSET:
            field_dict["ReleaseId"] = release_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if source_ref is not UNSET:
            field_dict["SourceRef"] = source_ref
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if notes is not UNSET:
            field_dict["Notes"] = notes
        if approved_by_user_id is not UNSET:
            field_dict["ApprovedByUserId"] = approved_by_user_id
        if approved_utc is not UNSET:
            field_dict["ApprovedUtc"] = approved_utc
        if approval_comment is not UNSET:
            field_dict["ApprovalComment"] = approval_comment
        if deploy_check_run_id is not UNSET:
            field_dict["DeployCheckRunId"] = deploy_check_run_id
        if smoke_test_check_run_id is not UNSET:
            field_dict["SmokeTestCheckRunId"] = smoke_test_check_run_id
        if health_check_run_id is not UNSET:
            field_dict["HealthCheckRunId"] = health_check_run_id
        if deployment_verification_check_run_id is not UNSET:
            field_dict["DeploymentVerificationCheckRunId"] = deployment_verification_check_run_id
        if rollback_check_run_id is not UNSET:
            field_dict["RollbackCheckRunId"] = rollback_check_run_id
        if rollback_verification_check_run_id is not UNSET:
            field_dict["RollbackVerificationCheckRunId"] = rollback_verification_check_run_id
        if request_history_summary is not UNSET:
            field_dict["RequestHistorySummary"] = request_history_summary
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc
        if verified_utc is not UNSET:
            field_dict["VerifiedUtc"] = verified_utc
        if rolled_back_utc is not UNSET:
            field_dict["RolledBackUtc"] = rolled_back_utc
        if monitoring_window_ends_utc is not UNSET:
            field_dict["MonitoringWindowEndsUtc"] = monitoring_window_ends_utc
        if last_monitored_utc is not UNSET:
            field_dict["LastMonitoredUtc"] = last_monitored_utc
        if last_regression_alert_utc is not UNSET:
            field_dict["LastRegressionAlertUtc"] = last_regression_alert_utc
        if latest_monitoring_summary is not UNSET:
            field_dict["LatestMonitoringSummary"] = latest_monitoring_summary

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.request_history_summary_result import RequestHistorySummaryResult  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        title = d.pop("Title")

        status = DeploymentStatusEnum(d.pop("Status"))

        verification_status = DeploymentVerificationStatusEnum(d.pop("VerificationStatus"))

        approval_required = d.pop("ApprovalRequired")

        check_run_ids = cast(list[str], d.pop("CheckRunIds"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        monitoring_failure_count = d.pop("MonitoringFailureCount")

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

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_workflow_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_profile_id = _parse_workflow_profile_id(d.pop("WorkflowProfileId", UNSET))

        def _parse_environment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_id = _parse_environment_id(d.pop("EnvironmentId", UNSET))

        def _parse_environment_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_name = _parse_environment_name(d.pop("EnvironmentName", UNSET))

        def _parse_release_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_id = _parse_release_id(d.pop("ReleaseId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_source_ref(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_ref = _parse_source_ref(d.pop("SourceRef", UNSET))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_notes(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        notes = _parse_notes(d.pop("Notes", UNSET))

        def _parse_approved_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        approved_by_user_id = _parse_approved_by_user_id(d.pop("ApprovedByUserId", UNSET))

        def _parse_approved_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                approved_utc_type_0 = datetime.datetime.fromisoformat(data)

                return approved_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        approved_utc = _parse_approved_utc(d.pop("ApprovedUtc", UNSET))

        def _parse_approval_comment(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        approval_comment = _parse_approval_comment(d.pop("ApprovalComment", UNSET))

        def _parse_deploy_check_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deploy_check_run_id = _parse_deploy_check_run_id(d.pop("DeployCheckRunId", UNSET))

        def _parse_smoke_test_check_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        smoke_test_check_run_id = _parse_smoke_test_check_run_id(d.pop("SmokeTestCheckRunId", UNSET))

        def _parse_health_check_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        health_check_run_id = _parse_health_check_run_id(d.pop("HealthCheckRunId", UNSET))

        def _parse_deployment_verification_check_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_verification_check_run_id = _parse_deployment_verification_check_run_id(
            d.pop("DeploymentVerificationCheckRunId", UNSET)
        )

        def _parse_rollback_check_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rollback_check_run_id = _parse_rollback_check_run_id(d.pop("RollbackCheckRunId", UNSET))

        def _parse_rollback_verification_check_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rollback_verification_check_run_id = _parse_rollback_verification_check_run_id(
            d.pop("RollbackVerificationCheckRunId", UNSET)
        )

        def _parse_request_history_summary(data: object) -> None | RequestHistorySummaryResult | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                request_history_summary_type_0 = RequestHistorySummaryResult.from_dict(data)

                return request_history_summary_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RequestHistorySummaryResult | Unset, data)

        request_history_summary = _parse_request_history_summary(d.pop("RequestHistorySummary", UNSET))

        def _parse_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        started_utc = _parse_started_utc(d.pop("StartedUtc", UNSET))

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        def _parse_verified_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                verified_utc_type_0 = datetime.datetime.fromisoformat(data)

                return verified_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        verified_utc = _parse_verified_utc(d.pop("VerifiedUtc", UNSET))

        def _parse_rolled_back_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                rolled_back_utc_type_0 = datetime.datetime.fromisoformat(data)

                return rolled_back_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        rolled_back_utc = _parse_rolled_back_utc(d.pop("RolledBackUtc", UNSET))

        def _parse_monitoring_window_ends_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                monitoring_window_ends_utc_type_0 = datetime.datetime.fromisoformat(data)

                return monitoring_window_ends_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        monitoring_window_ends_utc = _parse_monitoring_window_ends_utc(d.pop("MonitoringWindowEndsUtc", UNSET))

        def _parse_last_monitored_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_monitored_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_monitored_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_monitored_utc = _parse_last_monitored_utc(d.pop("LastMonitoredUtc", UNSET))

        def _parse_last_regression_alert_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_regression_alert_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_regression_alert_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_regression_alert_utc = _parse_last_regression_alert_utc(d.pop("LastRegressionAlertUtc", UNSET))

        def _parse_latest_monitoring_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        latest_monitoring_summary = _parse_latest_monitoring_summary(d.pop("LatestMonitoringSummary", UNSET))

        deployment = cls(
            id=id,
            title=title,
            status=status,
            verification_status=verification_status,
            approval_required=approval_required,
            check_run_ids=check_run_ids,
            created_utc=created_utc,
            monitoring_failure_count=monitoring_failure_count,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
            environment_id=environment_id,
            environment_name=environment_name,
            release_id=release_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            source_ref=source_ref,
            summary=summary,
            notes=notes,
            approved_by_user_id=approved_by_user_id,
            approved_utc=approved_utc,
            approval_comment=approval_comment,
            deploy_check_run_id=deploy_check_run_id,
            smoke_test_check_run_id=smoke_test_check_run_id,
            health_check_run_id=health_check_run_id,
            deployment_verification_check_run_id=deployment_verification_check_run_id,
            rollback_check_run_id=rollback_check_run_id,
            rollback_verification_check_run_id=rollback_verification_check_run_id,
            request_history_summary=request_history_summary,
            started_utc=started_utc,
            completed_utc=completed_utc,
            verified_utc=verified_utc,
            rolled_back_utc=rolled_back_utc,
            monitoring_window_ends_utc=monitoring_window_ends_utc,
            last_monitored_utc=last_monitored_utc,
            last_regression_alert_utc=last_regression_alert_utc,
            latest_monitoring_summary=latest_monitoring_summary,
        )

        deployment.additional_properties = d
        return deployment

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
